r"""玛薇卡中英文工坊封面
在本目录运行 E:\AI\ComfyUI_windows_portable\python_embeded\python.exe -B cover.py
输入为同目录 Mavuika_Art.png 与 Windows 字体，输出为两套 1920×1080 PNG 及 Steam JPG。
依赖 Pillow、NumPy、OpenCV、fontTools。固定沿用底图中的 sRGB 配置，重复运行不依赖上次输出。
"""
from pathlib import Path
from functools import lru_cache
from math import sin, cos, radians
import io
import os
import re
import random

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from fontTools.ttLib import TTFont

OUT = Path(__file__).resolve().parent
ART = OUT / 'Mavuika_Art.png'
ART_X = 747
JPEG_LIMIT = 1_000_000  # 同时满足十进制 1 MB 和 Steam 的 1 MiB 限制
FONTS = Path(os.environ.get('WINDIR', 'C:/Windows')) / 'Fonts'
SC, RM, IT = 'NotoSerifSC-VF.ttf', 'timesbd.ttf', 'timesi.ttf'
W, H = 1920, 1080
S = 3
X = np.arange(W, dtype=np.float32)[None,:]
Y = np.arange(H, dtype=np.float32)[:,None]
cv2.setNumThreads(4)


def sat(t):
    return np.clip(t, 0, 1)


def smooth(t):
    t = sat(t)
    return t*t*(3-2*t)


def haze(x,y,w,h):
    return np.exp(-((X-x)/w)**2-((Y-y)/h)**2)


def rgb(color):
    if isinstance(color, str):
        return np.array(list(bytes.fromhex(color.lstrip('#'))), np.float32)
    return np.asarray(color, np.float32)


def paint(base, color, opacity):
    base += (rgb(color)-base)*np.asarray(opacity, np.float32)[...,None]


def add(base,color,opacity):
    base += rgb(color)*np.asarray(opacity, np.float32)[...,None]


def gradient(t, stops):
    pos, colors = zip(*stops)
    return np.stack([np.interp(t, pos, comp).astype('f') for comp in zip(*map(rgb,colors))],-1)


def soften(a, r):
    k = max(1, int(r/4))
    if k==1:
        return cv2.GaussianBlur(a,(0,0),r)
    return cv2.resize(cv2.GaussianBlur(cv2.resize(a,(W//k,H//k),interpolation=cv2.INTER_AREA),
                                        (0,0),r/k),(W,H),interpolation=cv2.INTER_LINEAR)


def move(a,x,y):
    return cv2.warpAffine(a,np.float32([[1,0,x],[0,1,y]]),(W,H))


def extend(a,r):
    return cv2.dilate(a,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(r*2+1,r*2+1)))


def canvas():
    return Image.new('L',(S*W,S*H))


def mask(a):
    return cv2.resize(np.asarray(a),(W,H),interpolation=cv2.INTER_AREA).astype(np.float32)/255


def poly(a,pts,c=255):
    ImageDraw.Draw(a).polygon([(round(x*S),round(y*S)) for x,y in pts], fill=c)


def line(a,pts,w=1,c=255):
    ImageDraw.Draw(a).line([(round(x*S),round(y*S)) for x,y in pts],fill=c,width=max(1,round(w*S)),joint='curve')


def disk(a,x,y,r,c=255):
    ImageDraw.Draw(a).ellipse(((x-r)*S,(y-r)*S,(x+r)*S,(y+r)*S),fill=c)


def path(a,commands,project=lambda x,y:(x,y),c=255):
    # 绝对坐标三次、二次贝塞尔和折线，闭合轮廓。
    it=iter(re.findall(r'[MLQCZ]|[-\d.]+',commands))
    def point():
        return complex(float(next(it)),float(next(it)))
    pts=[]
    for op in it:
        if op=='Z':
            poly(a,[project(p.real,p.imag) for p in pts],c)
            pts=[]
        elif op in 'ML':
            pts.append(point())
        elif op=='C':
            p,q,r,s=pts[-1],point(),point(),point()
            for i in range(1,49):
                t=i/48
                pts.append((1-t)**3*p+3*t*(1-t)**2*q+3*t*t*(1-t)*r+t**3*s)
        elif op=='Q':
            p,q,r=pts[-1],point(),point()
            for i in range(1,33):
                t=i/32
                pts.append((1-t)**2*p+2*t*(1-t)*q+t*t*r)


@lru_cache(None)
def font_face(name,size,weight):
    f=ImageFont.truetype(str(FONTS/name),round(size*S))
    if name==SC:
        f.set_variation_by_axes([weight])
    with TTFont(FONTS/name) as tt:
        cmap=tt.getBestCmap()
    return f,cmap


def lettering(a,word,x,y,face,size,tracking=0,weight=900,slant=0,angle=0,stretch=1):
    f,cmap=font_face(face,size,weight)
    if not all(ord(ch) in cmap for ch in word):
        raise ValueError(f'Missing glyph in {face} for {word!r}')
    w=sum(f.getlength(ch)+tracking*S for ch in word)
    m=Image.new('L',(int(w+4*size*S),int(size*S*3)))
    d=ImageDraw.Draw(m)
    px=2*size*S
    for ch in word:
        d.text((px,size*S*1.8),ch,font=f,anchor='ls',fill=255)
        px+=f.getlength(ch)+tracking*S
    m=m.crop(m.getbbox())
    if stretch!=1:
        m=m.resize((m.width,round(m.height*stretch)),Image.Resampling.LANCZOS)
    if slant:
        u,v=m.size
        m=m.transform((u+round(abs(slant)*v)+4,v),Image.Transform.AFFINE,
            (1,slant,-max(0,slant*v),0,1,0),Image.Resampling.BICUBIC)
    if angle:
        m=m.rotate(angle,Image.Resampling.BICUBIC,expand=True)
    x0,y0=round(x*S-m.width/2),round(y*S-m.height/2)
    if not (0<x0 and x0+m.width<W*S and 0<y0 and y0+m.height<H*S):
        raise ValueError(f'Text exceeds canvas bounds: {word!r}')
    a.paste(255,(x0,y0),m)

# 三字题签。每笔单独起落，提按与外伸笔锋随字形调整。
MA = """
M -30 21 Q 14 24 60 12 L 86 -4 L 108 32 L 80 38 L 74 110 L 94 89 L 111 126
L 75 132 L 70 205 L 101 197 Q 75 236 2 272 L -23 223 L 25 215 L 30 137
L -2 140 L -16 117 L 31 114 L 34 41 L 4 44 Z

M 116 18 L 224 8 L 248 -6 L 274 20 L 264 35 L 252 136 L 207 139 L 221 31 L 140 39 Z
M 139 61 L 191 48 L 174 131 L 242 126 L 269 111 L 290 140 L 282 153
C 277 245 279 278 209 297 Q 209 268 153 247 L 211 250 Q 229 250 233 231 L 242 150
L 167 155 L 139 167 L 114 144 L 126 132 Z
M 107 188 L 188 177 L 206 159 L 233 195 L 119 213 Z
"""
WEI = """
M -10 31 L 71 24 L 66 -2 L 114 4 L 114 21 L 174 17 L 176 -12 L 225 -7 L 215 14
L 252 12 L 278 -7 L 307 24 L 208 34 L 199 52 L 169 53 L 171 37 L 113 41
L 113 54 L 77 58 L 74 44 L 7 51 Z

M 39 60 L 84 65 Q 60 96 -1 117 Q 22 91 39 60 Z
M 44 101 L 77 111 Q 77 128 57 145 L 64 148 L 58 268 L 13 290 L 20 169
Q 7 176 -6 180 Q 32 141 49 101 Z

M 91 73 L 116 76 L 114 111 L 126 110 L 126 57 L 164 61 L 159 108 L 172 107
L 176 70 L 203 64 L 201 113 L 188 123 L 108 130 L 92 136 Z
M 77 147 L 163 140 L 170 129 L 181 155 L 89 166 Z
M 95 173 L 125 179 L 141 178 L 160 164 L 190 182 L 181 193 L 176 222
L 212 204 L 160 267 L 134 243 L 144 231 L 145 195 L 128 196
Q 121 256 62 286 Q 96 243 95 173 Z

M 224 46 L 267 49 L 242 91 L 264 88 L 288 64 L 315 101 L 288 105
Q 283 162 258 206 Q 290 234 329 242 L 297 282 Q 260 259 240 233
Q 212 266 153 289 Q 200 248 223 207 Q 210 179 209 138 L 187 158
Q 213 106 225 41 Z
"""
KA = """
M 99 1 L 174 -25 L 163 56 L 219 48 L 247 21 L 283 64 L 161 80 L 157 127
L 246 119 L 330 77 L 278 142 L 75 157 L 21 164 L -9 139 L 108 131 Z
M 109 144 L 164 142 L 154 265 L 93 295 Q 105 252 109 144 Z
M 172 169 C 228 170 275 179 307 203 L 277 252 Q 239 205 172 169 Z
"""


def chinese_title():
    a=canvas()
    for glyph,x0,offset in ((MA,0,0),(WEI,301,0),(KA,617,1)):
        def project(x,y):
            u=x+x0
            return (129+u*.898+(155-y)*.204,384+(y+offset)*.936-(u-450)*.073)
        path(a,glyph,project)
        if glyph==WEI:
            path(a,"M 225 118 L 231 109 L 250 109 Q 245 146 236 171 Q 228 149 225 118 Z",project,0)
    return mask(a)


# 英文标题用独立轮廓。M、末尾的 A 向外挑出，AV 共用一段斜向负空间。
LATIN = {
    'M': """
M -33 -30 Q 4 -18 58 -18 L 89 126 L 124 -14 L 178 -19
L 158 1 L 156 205 Q 156 222 165 235 L 91 245
L 110 222 L 115 45 L 68 233 L 30 55 L 28 213
Q 26 237 45 241 L -11 252 Q 5 235 5 206 L 7 8 Z
""",
    'A': """
M -1 236 Q 8 224 13 204 L 65 -6 L 78 -11 L 131 206 L 145 224 L 74 237
L 87 217 L 78 172 L 40 176 L 31 215 L 44 229 Z
M 44 155 L 75 152 L 61 84 Z
""",
    'V': """
M -6 5 L 69 -6 L 54 13 L 85 151 L 115 15 L 100 1 L 149 -5
Q 141 5 135 27 L 81 233 L 63 243 L 7 23 Z
""",
    'U': """
M -3 4 L 70 -5 L 58 12 L 56 171 Q 56 211 79 211 Q 106 211 106 161
L 107 19 L 91 2 L 145 -5 L 130 17 L 128 161
Q 128 235 69 235 Q 11 235 11 174 L 12 20 Z
""",
    'I': """
M -2 5 L 75 -5 L 59 14 L 56 211 L 70 227 L -3 236 L 12 216 L 15 21 Z
""",
    'K': """
M -2 5 L 73 -5 L 58 14 L 56 110 L 110 9 L 95 0 L 160 -12
Q 141 2 128 24 L 88 90 L 134 207 L 145 232 Q 115 225 94 233
L 59 130 L 55 138 L 54 212 L 70 228 L -4 236 L 12 216 L 14 21 Z
""",
    'A_end': """
M -1 234 Q 11 217 15 198 L 74 -27 L 99 -42 L 150 187
Q 158 216 181 245 L 100 232 L 105 212 L 96 167 L 46 175
L 36 215 L 51 233 Z
M 52 150 L 92 144 L 74 55 Z
""",
}


def english_title():
    a=canvas()
    # MAVUIKA 的第二个 A 是加高、加长尾笔的收尾字形。
    for glyph,x0 in [('M',0),('A',182),('V',286),('U',450),('I',608),('K',696),('A_end',858)]:
        def project(x,y):
            u=x+x0
            return (129+u*.838+(115-y)*.205,399+y*1.02-(u-504)*.062)
        # 每个主轮廓可跨多行。A 的第二个闭合路径是留白。
        for i,outline in enumerate(LATIN[glyph].strip().rstrip('Z').split('Z')):
            path(a,outline+'Z',project,0 if i else 255)
    return mask(a)


# 底图和日轮
CX, CY = 536, 526


def polar(r,t):
    return CX+r*cos(radians(t)),CY+r*sin(radians(t))


def arc(a,r,t0,t1,w,c=255):
    line(a,[polar(r,t) for t in np.linspace(t0,t1,round(abs(t1-t0)*3+2))],w,c)


def star(a,x,y,u,v,angle=0,c=255):
    t=radians(angle)
    poly(a,[(x+xx*cos(t)-yy*sin(t),y+xx*sin(t)+yy*cos(t)) for xx,yy in
            [(0,-v),(.14*u,-.17*v),(u,0),(.16*u,.15*v),(0,v),(-.14*u,.17*v),(-u,0),(-.16*u,-.15*v)]],c)


def sky():
    r = np.hypot(X-CX,Y-CY)

    # 椭圆状的暗部与斜向霞光
    out=gradient(Y+X*.32,[(0,'170f21'),(370,'241628'),(700,'150f20'),(955,'231222'),(1250,'371020'),(1480,'c23319')])
    add(out,'6c240f',haze(805,26,411,272))
    add(out,'591505',haze(191,969,318,210))
    add(out,'31101e',haze(515,420,500,300))
    paint(out,'0e101d',.77*smooth((508-r)/178))
    add(out,'291111',haze(310,494,388,200))
    # 巨型太阳盘和分段刻线
    rays=canvas()
    edge=canvas()
    detail=canvas()
    for i in range(24):
        theta0=i*15
        def motif(pts,v):
            poly(rays,[polar(rad,theta0+offset) for offset,rad in pts],v)
        outer=600 if i%3==0 else 518
        motif([(-6,462),(-2.5,469),(0,outer),(2.5,469),(6,462),(0,475)],210)
        motif([(-6,458),(0,468),(6,458),(0,462)],215)
        motif([(-2,451),(0,440),(2,451),(0,457)],180)
        motif([(-7.5,449),(-5,428),(-2,434),(0,417),(2,434),(5,428),(7.5,449),(2,427),(0,441),(-2,427)],90)
        arc(edge,452,theta0-5.8,theta0+5.8,3,145)
        arc(edge,446,theta0-5.8,theta0-2.75,2,160)
        arc(edge,446,theta0+2.75,theta0+5.8,2,160)
        arc(detail,414,theta0-6,theta0+6,1.6,170)
        for j in range(-6,7):
            t=theta0+j*1.1
            line(detail,[polar(420,t),polar(424 if j else 430,t)],1.5,150)
        if i%3==0:
            arc(detail,493,theta0+5,theta0+40,1.1,230)
            arc(detail,502,theta0+8,theta0+35,1.5,110)
            for j in range(5):
                disk(detail,*polar(480,theta0+18.5+2*j),2 if j!=2 else 4,170)
    arc(edge,457,0,360,1.2)
    arc(edge,434,0,360,1.2,100)
    arc(detail,394,0,360,2.5,84)
    arc(detail,387,0,360,1,139)
    light=.16+.85*haze(211,245,182,147)+.78*haze(813,900,180,210)+.29*haze(741,134,242,156)+.46*haze(169,816,208,126)
    light*=1-.82*haze(72,536,178,130)
    light*=1-.58*haze(772,827,105,63)-.38*haze(268,839,96,53)
    add(out,'fa5618',mask(rays)*light*.96)
    add(out,'ff9341',mask(edge)*light)
    add(out,'ec7627',mask(detail)*light*.8)
    add(out,'fa390a',np.exp(-abs(r-455)/48)*light*.76)
    add(out,'ff9226',np.exp(-abs(r-457)/6)*light*.71)
    add(out,'ffd780',np.exp(-abs(r-457)/2)*light*.9)
    return out


def sparkfield(out):
    rng=random.Random(5823)
    flecks=canvas()
    sparks=canvas()
    for j in range(530):
        # 发梢和眼睛附近留白
        x,y=rng.choice([(36,520),(758,55),(263,943),(883,971),(1088,243),
                        (1740,26),(1810,955),(1080,881),(45,233)])
        x,y=rng.gauss(x,177),rng.gauss(y,136)
        if (x-528)**2+(y-550)**2<415**2 or (1125<x<1798 and 40<y<902):
            continue
        if (x>1880 and y<238) or (x>1000 and y>300 and y<780):
            continue
        size=1+rng.random()**5*9
        u,v=rng.uniform(.35,.7)*size,rng.uniform(1,2)*size
        value=rng.randrange(86,255)
        if j%4:
            poly(flecks,[(x-u,y+v*.82),(x+.18*u,y-v*.14),(x+2.7*u,y-v),
                         (x+u*.8,y+.36*v)],value)
        else:
            disk(flecks,x,y,max(.7,.36*size),value)
    for x,y,r in [(206,109,16),(179,783,10),(872,850,19),(897,715,7),
                   (78,352,10),(368,194,7),(619,346,8),(932,208,12),
                   (1172,99,13),(1793,882,9),(1012,726,23),(1270,866,9)]:
        star(sparks,x,y,.67*r,r,10)
    a,b=mask(flecks),mask(sparks)
    add(out,'fb3600',soften(a,6)*1.8)
    add(out,'ff8f20',a)
    add(out,'fb6002',soften(b,9)*2.8)
    add(out,'fff1a7',b)


def glints(out,lang):
    # 金字笔锋、日冕和掌中火种的反射光
    a=canvas()
    left=[(241,403,48,31,-9),(122,638,32,23,-20)] if lang=='zh' else [
          (265,406,48,31,-9),(114,659,32,23,-20)]
    for x,y,u,v,theta in left+[(980,429,53,27,-15),
                           (187,230,32,54,44),(880,838,21,32,46),
                           (535,117,22,19,0),(1191,863,92,60,-15),(1778,314,12,23,-9)]:
        star(a,x,y,u,v,theta)
        star(a,x,y,u*.23,v*.37,theta+45)
    m=mask(a)
    add(out,'ff3d00',soften(m,26)*2.48)
    add(out,'ffac34',soften(m,7)*1.56)
    paint(out,'ffffdc',m)
    add(out,'fc6c19',haze(1189,871,185,100)*.29)
    add(out,'ff9600',haze(1020,363,63,221)*.22)
    add(out,'f44903',haze(953,57,129,168)*.16)
    add(out,'b92404',haze(1763,12,180,215)*.25)
    add(out,'ff3c00',haze(1903,1006,173,202)*.44)
    add(out,'167d84',haze(153,1010,131,97)*.28)
    add(out,'2eedf1',haze(1070,270,74,99)*.14)


# 近景焰流。分层画出暗边、火舌、亮芯与夜魂青色的飞线。
def trails(out):
    flame=canvas()
    sun=canvas()
    ice=canvas()
    path(flame,"""
M -40 776 Q 35 893 221 963 Q 177 958 129 941
C 345 1033 403 993 546 1040 Q 515 1020 455 1008
Q 595 1046 717 1023 Q 682 1035 655 1042
Q 859 1034 1083 954 Q 962 1008 910 1026 Q 946 1022 970 1021
Q 865 1058 599 1097 L -40 1140 Z
M 60 807 Q 117 932 341 980 C 221 977 123 920 87 882 Q 135 909 182 924 Q 83 871 60 807 Z
M 435 1112 Q 802 1085 1094 978 Q 1020 1016 1042 1014
Q 1173 986 1255 918 Q 1201 981 1122 1007 Q 1288 956 1376 899
Q 1221 1031 966 1101 Z
M -36 246 Q 34 68 309 -37 L 218 -40 Q 115 16 68 57 Q 99 15 165 -9
Q 77 -4 21 87 Q 44 21 90 -36 L -27 -36 Z
M 55 131 Q 134 38 367 -25 L 308 -31 Q 138 29 55 131 Z
""")
    path(sun,"""
M -10 840 C 141 1021 479 1076 764 1047 Q 620 1074 513 1069
Q 681 1082 870 1038 Q 838 1056 799 1064 Q 940 1045 1047 990
C 954 1056 810 1098 680 1103 L 343 1100 Q 146 1084 -42 944
L -35 873 Q 0 928 141 987 Q 62 944 -10 840 Z
M -41 993 Q 112 1091 257 1096 L 134 1101 L -20 1040 Z
M 766 1111 Q 1105 1037 1294 945 Q 1131 1041 1038 1056 L 1097 1025 Q 967 1104 766 1111 Z
M -30 204 Q 22 85 189 12 Q 92 47 32 106 Q 10 116 59 33 L -27 127 Z
M 110 49 L 169 7 L 263 -24 Z
""")
    path(ice,"""
M -12 998 C 91 1110 434 1073 648 1018 Q 461 1072 337 1077
C 402 1077 579 1055 689 1022 Q 485 1101 197 1099 Q 47 1095 -12 1037 Z
M 509 1050 Q 834 1014 1016 939 Q 787 1035 509 1050 Z
M -40 905 Q 70 1024 208 1048 Q 48 1031 -40 944 Z
M 29 99 Q 203 -1 440 -25 L 247 -18 Q 106 26 29 99 Z
""")
    # 细小的飞焰和不规则碎星，沿火光的运动方向散开
    path(flame,"""
M 19 766 Q 28 800 65 837 Q 27 818 20 803 L 31 809 Z
M 365 982 Q 408 1006 466 1015 Q 407 1013 365 982 Z
M 853 989 L 893 966 L 975 952 Z
M 88 125 L 129 78 L 159 72 Z
M 636 1018 Q 841 988 849 961 Q 860 983 636 1018 Z
M 886 953 L 942 927 L 960 931 Z
""")
    star(ice,734,1005,47,67,14)
    star(ice,129,51,35,54,27)
    f,b,i=mask(flame),mask(sun),mask(ice)
    paint(out,'750e19',extend(f,3)*.85)
    paint(out,gradient(X+Y,[(0,'fe420e'),(308,'ffa326'),(860,'d90f0a'),(1243,'ff7111'),(1880,'ffb320'),(2437,'ff4114')]),f)
    add(out,'ff560a',soften(f,40)*.66)
    paint(out,'ffb821',extend(b,3))
    paint(out,'fff7a4',b)
    add(out,'ffab37',soften(b,12)*.47)
    paint(out,'21ccba',extend(i,1))
    paint(out,'98ffdf',i)
    add(out,'42ffd9',soften(i,11)*.60)


def crest(out):
    # 日轮顶端的小纹章 · 双翼托起焰心和塔尖
    a=canvas()
    cut=canvas()
    gem=canvas()
    x,y=536,155
    for k in [-1,1]:
        def center(u,v):
            return x+k*u,y+v
        def wing(pts,c=255):
            poly(a,[center(u,v) for u,v in pts],c)
        wing([(0,-92),(8,-47),(29,-19),(17,-23),(36,6),(18,13),(0,60)])
        wing([(43,-14),(73,-34),(60,-12),(87,-20),(64,1),(104,-9),(90,1),(173,2),
              (72,8),(36,20),(47,6),(38,4),(49,-10)])
        wing([(31,24),(78,11),(59,24),(20,34)])
        wing([(23,41),(42,33),(12,45)])
        wing([(0,-78),(3,-43),(14,-19),(0,-33)],150)
        wing([(103,-5),(124,-8),(161,-4)])
        poly(cut,[center(0,-34),center(23,2),center(0,43)])
        poly(gem,[center(0,-20),center(12,1),center(0,25)])
        for j in range(3):
            disk(a,*center(103+j*12,12+j*.4),2.5-j*.6)
    m=mask(a)
    d=mask(cut)
    jewel=mask(gem)
    paint(out,'2b0d18',soften(extend(m,8),9)*.98)
    add(out,'ff5807',soften(m,12)*.78)
    paint(out,'650c05',extend(m,2))
    paint(out,gradient(Y,[(60,'ff8a0c'),(141,'ffdd67'),(159,'fffdd1'),(181,'ff9126'),(211,'f43c08')]),m)
    paint(out,'56151a',d)
    add(out,'ff5f0e',soften(jewel,12)*1.4)
    paint(out,'fffde0',jewel)


def halftone(out):
    # 对角网点，从两处火舌的根部隐入背景
    a=canvas()
    for y in range(-6,1081,10):
        for x in range((y//10%2)*10,1921,20):
            amount=max(1-((x-4)/206)**2-((y-943+.33*x)/134)**2,
                       1-((x-839)/193)**2-((y+8+.45*(x-838))/112)**2,
                       1-((x-34)/111)**2-((y-160+.5*x)/173)**2,
                       1-((x-1912)/141)**2-((y-26+.52*(x-1912))/92)**2)
            if amount>.05:
                disk(a,x,y,amount*5.2,round(255*amount**.5))
    add(out,'f45315',mask(a)*.39)


def adorn(out):
    halftone(out)
    crest(out)


def finish(out,lang):
    trails(out)
    sparkfield(out)
    glints(out,lang)


# 副题、铭牌与金属浮雕字面
def typeset(out,lang):
    header=canvas()
    sub=canvas()
    footer=canvas()
    if lang=='zh':
        lettering(header,'杀戮尖塔',370,272,SC,64,7,900,.09)
        lettering(header,'2',537,271,RM,82,0,900,.09)
        lettering(header,'同人角色模组',746,274,SC,35,6,840,.09)
        star(header,593,272,9,17,4)
        lettering(sub,'MAVUIKA',519,735,RM,79,21,900,.12,4.1)
        lettering(footer,'by',485,842,IT,28,.8)
        lettering(footer,'苦花',538,839,SC,27,3,700)
        ink=chinese_title()
    elif lang=='en':
        lettering(header,'SLAY THE SPIRE 2',381,272,RM,34,1.65,900,.09,stretch=1.30)
        star(header,570,272,9,16,4)
        lettering(header,'CHARACTER MOD',730,272,RM,28,1.45,900,.09,stretch=1.30)
        lettering(sub,'THE PYRO ARCHON',519,735,RM,48,5,900,.12,4.1,stretch=1.28)
        lettering(footer,'by',449,842,IT,28,.8)
        lettering(footer,'Nigahana',538,842,RM,30,1)
        ink=english_title()
    else:
        raise ValueError(f'Unknown language: {lang}')
    rules=canvas()
    for k in [-1,1]:
        def rule(u,v):
            return (519+k*u,735-k*u*.071+v)
        poly(rules,[rule(305,0),rule(323,-9),rule(430,0),rule(323,7)])
        poly(rules,[rule(322,15),rule(402,7),rule(332,19)])
    for item,color in [(footer,'ffe4b2'),(header,'fff1c7'),(sub,'ffdf91'),(rules,'ffad44')]:
        f=mask(item)
        paint(out,'110916',.82*soften(extend(f,4),5))
        add(out,'fa490b',.55*soften(f,13))
        paint(out,color,f)
    emboss(out,ink)


def emboss(out,ink):
    paint(out,'100817',.9*soften(extend(ink,28),26))
    cast=move(ink,-4,12)
    add(out,'f72d06',.68*soften(cast,23))
    paint(out,'360c12',extend(cast,7))
    paint(out,'fe4f14',extend(cast,2))
    paint(out,'a51b0e',cast)
    paint(out,'280c1c',extend(ink,5))
    paint(out,'ff8a2b',extend(ink,2))
    t=Y+(X-540)*.078+12
    gold=gradient(t,[(340,'ffdb78'),(395,'fff5bc'),(450,'fffbe3'),(514,'fff9da'),(570,'ffdb79'),(664,'ff9930'),(725,'ffe091')])
    # 曲面反光与倒角
    sheen=smooth((t-544+X*.045+((X-550)/63)**2)/1.8)
    add(gold,'ffbd37',sheen*.141)
    paint(gold,'fffde3',sat(ink-move(ink,-1,4))*.94)
    paint(gold,'ed6a0d',sat(ink-move(ink,1,-3))*.87)
    paint(out,gold,ink)


def backdrop():
    # 左侧仍按原始几何路径绘制，右侧沿用从本目录旧无损母版分离的《火墙》底图。
    out=sky()
    adorn(out)
    with Image.open(ART) as art:
        art.load()
        if art.size!=(W-ART_X,H) or art.mode!='RGBA':
            raise ValueError('Unexpected size or mode for '+ART.name)
        pixels=np.asarray(art)
        paint(out[:,ART_X:],pixels[:,:,:3],pixels[:,:,3].astype(np.float32)/255)
        profile=art.info['icc_profile']
    return out,profile


def render_pair(base):
    zh,en=base,base.copy()
    for lang,frame in [('zh',zh),('en',en)]:
        typeset(frame,lang)
        finish(frame,lang)
    # 最后一个 A 的投影止于掌心火柱前，让火焰和人物在两版中完全一致。
    fade=smooth((X[:,988:1010]-988)/22)
    paint(en[:,988:1010],zh[:,988:1010],fade)
    en[:,1010:]=zh[:,1010:]
    for lang,frame in [('zh',zh),('en',en)]:
        yield lang,Image.fromarray(np.uint8(np.clip(frame+.5,0,255)))


def encode(poster,profile):
    buf=io.BytesIO()
    poster.save(buf,format='PNG',compress_level=9,icc_profile=profile)
    master=buf.getvalue()
    for q in range(100,79,-1):
        buf=io.BytesIO()
        poster.save(buf,'JPEG',quality=q,subsampling=0,optimize=True,icc_profile=profile)
        if buf.tell()<JPEG_LIMIT:
            return master,buf.getvalue(),q
    raise ValueError('JPEG size exceeded')


def export():
    base,profile=backdrop()
    outputs={}
    prefixes={'zh':'Mavuika_v1.0.0','en':'Mavuika_EN'}
    for lang,poster in render_pair(base):
        prefix=prefixes[lang]
        master,steam,q=encode(poster,profile)
        print(f'{lang}  JPEG 4:4:4, quality {q}')
        for suffix,fmt,data in [('_Master.png','PNG',master),('_Steam.jpg','JPEG',steam)]:
            target=OUT/(prefix+suffix)
            with Image.open(io.BytesIO(data)) as im:
                im.load()
                if (im.format!=fmt or im.mode!='RGB' or im.size!=(W,H)
                        or im.info.get('icc_profile')!=profile):
                    raise ValueError(f'Invalid output: {target}')
                if fmt=='PNG' and not np.array_equal(np.asarray(im),np.asarray(poster)):
                    raise ValueError('PNG roundtrip failed')
                if fmt=='JPEG' and len(data)>=JPEG_LIMIT:
                    raise ValueError('Steam JPEG too large')
            outputs[target]=data
    for target,data in outputs.items():
        target.write_bytes(data)
        print(f'{target}  {W}x{H}  {len(data):,} bytes')


if __name__=='__main__':
    export()
