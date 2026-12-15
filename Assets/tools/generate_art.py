#!/usr/bin/env python3
"""Generates ALL original pixel art + audio for Milestone 1 into ./Assets. Run: python3 tools/generate_art.py"""
import os, math, random, wave, struct
from PIL import Image, ImageDraw
random.seed(7)
ROOT = os.path.join(os.path.dirname(__file__), "..", "Assets")
def out(p): 
    p = os.path.join(ROOT, p); os.makedirs(os.path.dirname(p), exist_ok=True); return p
OUTLINE = (20, 16, 24, 255)

def outline(img):
    """Adds a 1px dark outline around opaque pixels (classic arcade look)."""
    w, h = img.size; src = img.load(); dst = img.copy(); d = dst.load()
    for y in range(h):
        for x in range(w):
            if src[x, y][3] == 0:
                for dx, dy in ((1,0),(-1,0),(0,1),(0,-1)):
                    nx, ny = x+dx, y+dy
                    if 0 <= nx < w and 0 <= ny < h and src[nx, ny][3] > 0:
                        d[x, y] = OUTLINE; break
    return dst

def R(d, x0, y0, x1, y1, c): d.rectangle([x0, y0, x1, y1], fill=c)

# ---------------------------------------------------------------- soldiers (canvas 24x32, pivot bottom-centre)
PAL_PLAYER = dict(skin=(240,190,150,255), hat=(200,30,40,255), jacket=(96,110,52,255), jacket2=(70,82,38,255), pants=(60,64,48,255), boot=(50,36,28,255), belt=(150,110,50,255))
PAL_ENEMY  = dict(skin=(230,180,140,255), hat=(70,90,120,255), jacket=(80,110,150,255), jacket2=(58,84,120,255), pants=(60,70,96,255), boot=(36,30,30,255), belt=(120,100,70,255))
PAL_HEAVY  = dict(skin=(230,180,140,255), hat=(110,110,120,255), jacket=(120,126,138,255), jacket2=(86,92,104,255), pants=(70,74,84,255), boot=(36,30,30,255), belt=(180,150,60,255))
PAL_SNIPER = dict(skin=(230,180,140,255), hat=(230,230,235,255), jacket=(200,205,215,255), jacket2=(150,160,175,255), pants=(130,140,155,255), boot=(40,40,44,255), belt=(90,90,100,255))

def soldier(p, pose, frame=0, heavy=False, helmet=False):
    img = Image.new("RGBA", (24, 32), (0,0,0,0)); d = ImageDraw.Draw(img)
    top = 3; legY = 20; legH = 10
    lx, rx = 8, 13; llh = rlh = legH; loff = roff = 0
    if pose == "run":
        s = [(-3, 2, 0, 2), (-1, 1, 0, 0), (2, -3, 2, 0), (1, -1, 0, 0)][frame % 4]
        lx += s[0]; rx += s[1]; llh -= s[2]; rlh -= s[3]
    elif pose == "jump":
        lx -= 1; rx += 2; llh = 7; rlh = 8
    elif pose == "crouch":
        top += 8; legY = 28; llh = rlh = 4
    elif pose == "idle":
        top += (1 if frame % 2 else 0)
    if pose == "idle" and frame % 2: legY += 0
    # legs + boots
    R(d, lx, legY, lx+3, legY+llh-1, p["pants"]); R(d, lx, legY+llh-3, lx+4, legY+llh-1, p["boot"])
    R(d, rx, legY, rx+3, legY+rlh-1, p["pants"]); R(d, rx, legY+rlh-3, rx+4, legY+rlh-1, p["boot"])
    if pose == "crouch": R(d, 6, 24, 17, 27, p["pants"])
    # torso
    R(d, 7, top+7, 16, top+16, p["jacket"]); R(d, 7, top+12, 16, top+13, p["belt"]); R(d, 7, top+14, 16, top+16, p["jacket2"])
    if heavy: R(d, 6, top+7, 17, top+11, (150,155,165,255))   # chest plate
    # head
    R(d, 9, top, 15, top+6, p["skin"]); R(d, 13, top+2, 14, top+3, (20,20,30,255))
    if helmet: R(d, 8, top-2, 16, top+2, p["hat"])
    else: R(d, 8, top, 16, top+1, p["hat"]); R(d, 15, top+1, 17, top+2, p["hat"])
    # back arm stub (gun arm is a separate sprite)
    R(d, 6, top+8, 7, top+13, p["jacket2"])
    return outline(img)

def death_frames(p, helmet=False, heavy=False):
    base = soldier(p, "idle", 0, heavy, helmet); res = []
    for ang in (35, 70, 90):
        big = Image.new("RGBA", (40, 40), (0,0,0,0)); big.paste(base, (8, 8))
        rot = big.rotate(ang, resample=Image.NEAREST)
        res.append(rot.crop((4, 8, 36, 40)))
    return res

def save_soldier(folder, name, p, helmet=False, heavy=False):
    for i in range(2): soldier(p, "idle", i, heavy, helmet).save(out(f"Art/{folder}/{name}_idle_{i}.png"))
    for i in range(4): soldier(p, "run", i, heavy, helmet).save(out(f"Art/{folder}/{name}_run_{i}.png"))
    soldier(p, "jump", 0, heavy, helmet).save(out(f"Art/{folder}/{name}_jump_0.png"))
    soldier(p, "crouch", 0, heavy, helmet).save(out(f"Art/{folder}/{name}_crouch_0.png"))
    for i, f in enumerate(death_frames(p, helmet, heavy)): f.save(out(f"Art/{folder}/{name}_death_{i}.png"))

save_soldier("Characters", "player", PAL_PLAYER)
save_soldier("Enemies", "soldier", PAL_ENEMY, helmet=True)
save_soldier("Enemies", "heavy", PAL_HEAVY, helmet=True, heavy=True)
save_soldier("Enemies", "sniper", PAL_SNIPER, helmet=False)

# ---------------------------------------------------------------- weapons (pointing right, pivot = left-centre)
def gun(name, w, h, body, detail):
    img = Image.new("RGBA", (w, h), (0,0,0,0)); d = ImageDraw.Draw(img)
    R(d, 0, 1, w-1, h-3, body); R(d, w//3, h-3, w//3+2, h-1, detail); R(d, 0, 0, 3, h-2, detail)
    R(d, w-3, 0, w-1, 1, detail)
    outline(img).save(out(f"Art/Weapons/{name}.png"))
gun("rifle", 18, 6, (70,72,80,255), (130,100,60,255))
gun("smg", 13, 6, (60,62,70,255), (40,40,44,255))
gun("shotgun", 20, 6, (120,86,52,255), (60,60,66,255))
gun("enemy_rifle", 18, 6, (60,50,40,255), (110,90,60,255))
gun("sniper_rifle", 26, 5, (50,54,60,255), (30,30,34,255))

# projectiles
def bullet(name, c, w=6, h=3):
    img = Image.new("RGBA", (w, h), (0,0,0,0)); d = ImageDraw.Draw(img); R(d, 0, 0, w-1, h-1, c); R(d, w-2, 0, w-1, h-1, (255,255,220,255)); img.save(out(f"Art/Weapons/{name}.png"))
bullet("bullet_player", (255,200,40,255)); bullet("bullet_enemy", (255,90,70,255))
g = Image.new("RGBA", (8, 8), (0,0,0,0)); d = ImageDraw.Draw(g); d.ellipse([1,1,6,6], fill=(70,90,50,255)); R(d, 3, 0, 4, 1, (180,180,180,255)); outline(g).save(out("Art/Weapons/grenade.png"))

# ---------------------------------------------------------------- effects
def explosion(i):
    s = 48; img = Image.new("RGBA", (s, s), (0,0,0,0)); d = ImageDraw.Draw(img)
    r = [6, 14, 20, 22, 18][i]; cols = [(255,255,200),(255,210,60),(255,120,30),(190,50,20),(70,60,60)]
    for k in range(3):
        rr = max(2, r - k*5); c = cols[min(len(cols)-1, i+k)] + (255 if i < 4 else 160,)
        d.ellipse([s//2-rr, s//2-rr, s//2+rr, s//2+rr], fill=c)
    for _ in range(10 + i*2):
        a = random.random()*6.28; dist = r + random.randint(0, 4 + i*2); x = s//2 + math.cos(a)*dist; y = s//2 + math.sin(a)*dist
        d.rectangle([x-1, y-1, x+1, y+1], fill=(255,200,60,255) if i < 3 else (60,50,50,200))
    img.save(out(f"Art/Effects/explosion_{i}.png"))
for i in range(5): explosion(i)
mf = Image.new("RGBA", (10, 8), (0,0,0,0)); d = ImageDraw.Draw(mf); d.polygon([(0,4),(5,0),(9,3),(9,4),(5,7)], fill=(255,230,120,255)); R(d, 0, 3, 5, 4, (255,255,255,255)); mf.save(out("Art/Effects/muzzle_flash.png"))
sn = Image.new("RGBA", (3, 3), (0,0,0,0)); d = ImageDraw.Draw(sn); R(d, 0, 0, 2, 2, (255,255,255,230)); sn.save(out("Art/Effects/snow_flake.png"))

# ---------------------------------------------------------------- environment
def tile_ground_top():
    img = Image.new("RGBA", (16, 16), (110,78,52,255)); d = ImageDraw.Draw(img)
    for _ in range(18): x, y = random.randint(0,15), random.randint(5,15); d.point((x, y), fill=(86,60,42,255))
    R(d, 0, 0, 15, 4, (238,244,250,255)); R(d, 0, 4, 15, 5, (190,205,225,255))
    for x in range(0, 16, 3): R(d, x, 5, x+1, 6 + (x % 2), (225,235,245,255))
    img.save(out("Art/Environments/ground_top.png"))
    img = Image.new("RGBA", (16, 16), (100,70,48,255)); d = ImageDraw.Draw(img)
    for _ in range(26): d.point((random.randint(0,15), random.randint(0,15)), fill=random.choice([(80,56,40,255),(124,90,60,255)]))
    img.save(out("Art/Environments/ground_fill.png"))
tile_ground_top()
def platform():
    img = Image.new("RGBA", (16, 16), (0,0,0,0)); d = ImageDraw.Draw(img)
    R(d, 0, 0, 15, 2, (240,246,252,255)); R(d, 0, 3, 15, 11, (120,124,134,255)); R(d, 0, 9, 15, 11, (86,90,100,255))
    for x in (2, 8, 14): d.point((x, 6), fill=(60,62,70,255))
    outline(img).save(out("Art/Environments/platform.png"))
platform()
def crate():
    img = Image.new("RGBA", (16, 16), (0,0,0,0)); d = ImageDraw.Draw(img); R(d, 0, 0, 15, 15, (150,106,56,255)); R(d, 0, 0, 15, 1, (230,236,244,255))
    R(d, 1, 2, 14, 14, (176,128,70,255)); d.line([(1,2),(14,14)], fill=(110,76,40,255)); d.line([(14,2),(1,14)], fill=(110,76,40,255)); R(d, 0, 2, 1, 15, (110,76,40,255)); R(d, 14, 2, 15, 15, (110,76,40,255))
    outline(img).save(out("Art/Environments/crate.png"))
crate()
def barrel():
    img = Image.new("RGBA", (12, 16), (0,0,0,0)); d = ImageDraw.Draw(img); R(d, 1, 0, 10, 15, (180,40,30,255)); R(d, 1, 0, 10, 2, (225,230,240,255)); R(d, 0, 4, 11, 5, (120,24,20,255)); R(d, 0, 10, 11, 11, (120,24,20,255)); R(d, 4, 6, 7, 9, (255,220,40,255)); R(d, 5, 7, 6, 8, (20,20,20,255))
    outline(img).save(out("Art/Environments/barrel.png"))
barrel()
def tree():
    img = Image.new("RGBA", (28, 48), (0,0,0,0)); d = ImageDraw.Draw(img); R(d, 12, 38, 15, 47, (84,58,40,255))
    for i, (y, w) in enumerate([(2, 5), (12, 8), (22, 11), (32, 13)]):
        d.polygon([(14, y), (14-w, y+12), (14+w, y+12)], fill=(34,84,66,255)); d.polygon([(14, y), (14-w//2-1, y+6), (14+w//2+1, y+6)], fill=(236,242,250,255))
    outline(img).save(out("Art/Environments/tree.png"))
tree()
def building(w=96, h=128):
    img = Image.new("RGBA", (w, h), (0,0,0,0)); d = ImageDraw.Draw(img); R(d, 0, 12, w-1, h-1, (92,70,66,255))
    for y in range(14, h, 6):
        for x in range(0 + (y//6 % 2)*6, w, 12): R(d, x, y, x+10, y+4, (104,78,72,255))
    R(d, 0, 4, w-1, 14, (236,242,250,255)); R(d, 0, 12, w-1, 14, (176,190,210,255))
    for cx in range(10, w-14, 26):
        for cy in range(28, h-24, 32):
            R(d, cx, cy, cx+12, cy+18, (30,28,36,255)); R(d, cx-1, cy-3, cx+13, cy-1, (236,242,250,255)); R(d, cx+2, cy+3, cx+5, cy+8, (255,200,90,255)) if (cx+cy)%3==0 else None
    R(d, w//2-8, h-30, w//2+8, h-1, (50,36,30,255))
    outline(img).save(out("Art/Environments/building.png"))
building()
def far_ruins():
    w, h = 128, 90; img = Image.new("RGBA", (w, h), (0,0,0,0)); d = ImageDraw.Draw(img); c = (132,138,160,255)
    for x0, bw, bh in [(0,22,50),(24,16,76),(42,28,40),(72,18,86),(92,14,58),(108,20,44)]:
        R(d, x0, h-bh, x0+bw, h-1, c); R(d, x0, h-bh, x0+bw, h-bh+2, (210,218,236,255))
        for k in range(3): R(d, x0+3+k*5, h-bh+8, x0+5+k*5, h-bh+12, (104,110,134,255))
    img.save(out("Art/Environments/far_ruins.png"))
far_ruins()
def sky():
    img = Image.new("RGBA", (8, 128), (0,0,0,255)); px = img.load()
    for y in range(128):
        t = y/127; px_c = (int(70+120*t), int(86+112*t), int(116+100*t), 255)
        for x in range(8): px[x, y] = px_c
    img.save(out("Art/Environments/sky.png"))
sky()
def truck():
    w, h = 72, 36; img = Image.new("RGBA", (w, h), (0,0,0,0)); d = ImageDraw.Draw(img)
    R(d, 0, 10, 46, 28, (76,86,60,255)); R(d, 0, 10, 46, 12, (232,240,248,255)); R(d, 0, 24, 46, 28, (56,64,44,255))   # bed
    R(d, 48, 8, 71, 28, (84,96,64,255)); R(d, 52, 12, 66, 20, (150,190,210,255)); R(d, 48, 6, 70, 8, (232,240,248,255)); R(d, 68, 24, 71, 28, (255,230,120,255))
    R(d, 0, 28, 71, 30, (40,40,44,255))
    for cx in (10, 30, 58):
        d.ellipse([cx-6, 24, cx+6, 35], fill=(30,30,34,255)); d.ellipse([cx-2, 28, cx+2, 32], fill=(140,140,150,255))
    outline(img).save(out("Art/Vehicles/truck.png"))
truck()

# ---------------------------------------------------------------- pickups, level objects, UI
def pickup(name, col, sym):
    img = Image.new("RGBA", (12, 12), (0,0,0,0)); d = ImageDraw.Draw(img); R(d, 0, 0, 11, 11, col); R(d, 1, 1, 10, 10, (240,240,240,255)); 
    if sym == "plus": R(d, 5, 2, 6, 9, col); R(d, 2, 5, 9, 6, col)
    if sym == "bullet": R(d, 4, 2, 7, 9, (200,150,40,255)); R(d, 4, 2, 7, 3, (120,90,30,255))
    if sym == "gren": d.ellipse([3,3,8,8], fill=(70,90,50,255))
    outline(img).save(out(f"Art/Environments/{name}.png"))
pickup("pickup_health", (210,40,40,255), "plus"); pickup("pickup_ammo", (60,60,70,255), "bullet"); pickup("pickup_grenade", (60,90,50,255), "gren")
fl = Image.new("RGBA", (16, 32), (0,0,0,0)); d = ImageDraw.Draw(fl); R(d, 1, 0, 2, 31, (190,190,200,255)); d.polygon([(3,2),(14,6),(3,10)], fill=(220,60,50,255)); outline(fl).save(out("Art/Environments/checkpoint.png"))
ar = Image.new("RGBA", (32, 20), (0,0,0,0)); d = ImageDraw.Draw(ar); d.polygon([(0,6),(18,6),(18,0),(31,10),(18,19),(18,13),(0,13)], fill=(255,210,50,255)); outline(ar).save(out("Art/UI/go_arrow.png"))
pt = Image.new("RGBA", (32, 32), (0,0,0,0)); d = ImageDraw.Draw(pt); R(d, 6, 4, 25, 27, (200,40,40,255)); R(d, 6, 4, 25, 8, (240,200,60,255)); R(d, 10, 12, 21, 23, (90,100,50,255)); outline(pt).save(out("Art/UI/portrait.png"))
w1 = Image.new("RGBA", (4, 4), (255,255,255,255)); w1.save(out("Art/UI/white.png"))

# ---------------------------------------------------------------- audio (procedural, original)
SR = 22050
def wav(path, samples):
    with wave.open(out(path), "w") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR)
        f.writeframes(b"".join(struct.pack("<h", max(-32767, min(32767, int(s*32767)))) for s in samples))
def noise_burst(dur, decay, lp=0.5, vol=0.8):
    n = int(SR*dur); y = 0; res = []
    for i in range(n):
        y = y + lp*((random.random()*2-1) - y); res.append(y*math.exp(-i/(SR*decay))*vol)
    return res
def tone(freqs, dur, vol=0.4, shape="sq"):
    n = int(SR*dur); res = []
    for i in range(n):
        t = i/SR; f = freqs[min(len(freqs)-1, int(i/n*len(freqs)))]; ph = (t*f) % 1
        v = (1 if ph < .5 else -1) if shape == "sq" else math.sin(ph*6.283)
        res.append(v*vol*(1 - i/n))
    return res
wav("Resources/Audio/SFX/shoot.wav", [a*0.9 for a in noise_burst(0.12, 0.03, 0.6)])
wav("Resources/Audio/SFX/shoot_enemy.wav", [a*0.7 for a in noise_burst(0.1, 0.03, 0.35)])
wav("Resources/Audio/SFX/shotgun.wav", noise_burst(0.3, 0.08, 0.3, 1.0))
wav("Resources/Audio/SFX/explosion.wav", noise_burst(0.9, 0.25, 0.08, 1.0))
wav("Resources/Audio/SFX/jump.wav", tone([300, 400, 520], 0.12, 0.3))
wav("Resources/Audio/SFX/pickup.wav", tone([660, 880, 1320], 0.18, 0.3))
wav("Resources/Audio/SFX/hurt.wav", tone([220, 160, 110], 0.2, 0.4))
wav("Resources/Audio/SFX/reload.wav", noise_burst(0.05, 0.02, 0.9) + [0]*int(SR*0.12) + noise_burst(0.07, 0.03, 0.9))
wav("Resources/Audio/SFX/click.wav", tone([900], 0.05, 0.3))
wav("Resources/Audio/SFX/throw.wav", noise_burst(0.15, 0.06, 0.15, 0.4))
wav("Resources/Audio/SFX/death.wav", tone([300, 200, 140, 90], 0.4, 0.4))
# music: 8-bar minor-key loop, square lead + bass
notes = {"A2":110,"C3":130.8,"E3":164.8,"G3":196,"A3":220,"C4":261.6,"D4":293.7,"E4":329.6,"G4":392,"F2":87.3,"G2":98}
bass = ["A2","A2","A2","A2","F2","F2","G2","G2"]; lead = ["A3","C4","E4","C4","A3","C4","D4","E4","G4","E4","D4","C4","E4","D4","C4","A3"]
mus = []; beat = 0.25
for bar in range(8):
    for step in range(4):
        b = tone([notes[bass[bar]]], beat*2/2, 0.25); mus += b[:int(SR*beat)] if len(b) >= int(SR*beat) else b
for i in range(len(mus)): pass
lead_track = []
for n in lead*2: lead_track += tone([notes[n]], beat, 0.18)
L = min(len(mus), len(lead_track)); mix = [mus[i] + lead_track[i] for i in range(L)]
wav("Resources/Audio/Music/level1.wav", mix)
print("Art + audio generated.")
