"""Original synthesized wildlife-inspired effects; no sampled recordings or dependencies."""
from pathlib import Path
import math, random, struct, wave, json

RATE = 24000
DEST = Path(__file__).resolve().parents[1] / 'Assets/Resources/Audio'
DEST.mkdir(parents=True, exist_ok=True)
rng = random.Random(107)
report = {}

def save(name, samples, peak=.78):
    maximum=max(abs(v) for v in samples) or 1
    samples=[v*peak/maximum for v in samples]
    with wave.open(str(DEST/(name+'.wav')), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE)
        w.writeframes(struct.pack('<'+'h'*len(samples),*(round(v*32767) for v in samples)))
    report[name]={'seconds':round(len(samples)/RATE,3),'peak':round(max(abs(v) for v in samples),3),'rms':round(math.sqrt(sum(v*v for v in samples)/len(samples)),4)}

def effect(duration, sound):
    phase=0; low=0; out=[]
    for i in range(round(duration*RATE)):
        t=i/RATE; u=t/duration; noise=rng.uniform(-1,1); low+=.13*(noise-low)
        frequency,envelope,tonal,airy=sound(t,u)
        phase+=2*math.pi*frequency/RATE
        edge=min(1,t/.008,(duration-t)/.015)
        out.append(edge*envelope*(tonal*(math.sin(phase)+.15*math.sin(phase*2))+airy*low))
    return out

call=effect(1.85,lambda t,u: (
    (1500+1300*min(1,t/.30)**.7) if t<.34 else 2550-950*max(0,(t-.42)/1.43)+240*math.sin(2*math.pi*(12*t+3*t*t)),
    (math.sin(math.pi*min(1,t/.34))**.45 if t<.34 else 0 if t<.43 else (1-(t-.43)/1.42)**.8), .7,.035))
# A quiet reflected call adds distance without requiring runtime reverb.
dry=call[:]
for delay,gain in ((.13,.13),(.25,.06)):
    offset=round(delay*RATE)
    for i in range(offset,len(call)): call[i]+=dry[i-offset]*gain
save('kite-call',call,.72)
save('wing',effect(.48,lambda t,u:(75+50*math.sin(u*math.pi),math.sin(u*math.pi)**1.6,.09,1)),.55)
save('snatch',effect(.62,lambda t,u:(660*2**(int(u*4)/2),math.exp(-u*2.5),.65,.08)),.64)
save('impact',effect(.42,lambda t,u:(120*math.exp(-u*3)+35,math.exp(-u*7),.5,.85)),.72)
save('bark',effect(.46,lambda t,u:(170+38*math.sin(u*math.pi*2),math.sin(min(1,u*2)*math.pi)**.5 if u<.5 else .5*math.sin((u-.5)*2*math.pi)**.6,.6,.55)),.62)
save('cat',effect(.55,lambda t,u:(650-270*u+45*math.sin(u*6),math.sin(u*math.pi)**.6,.8,.16)),.5)
save('alert',effect(.48,lambda t,u:(1040 if int(u*6)%2==0 else 780,.6 if int(u*6)%2==0 else .25,.6,.02)),.42)
save('launch',effect(.42,lambda t,u:(300+u*950,math.sin(u*math.pi),.28,.8)),.5)
save('finish',effect(1.25,lambda t,u:([784,659,523,392][min(3,int(u*4))],math.exp(-(u*4%1)*4)*(1-u*.5),.7,0)),.55)
save('net',effect(.55,lambda t,u:(140+700*(1-u),math.sin(u*math.pi)**.7,.06,1)),.48)
for name,duration in [('sea',8),('wind',4)]:
    values=[]; low=0
    for i in range(RATE*duration):
        t=i/RATE;low+=(rng.uniform(-1,1)-low)*(.045 if name=='sea' else .12)
        pulse=.55+.35*math.sin(2*math.pi*t/duration-.9)+.1*math.sin(2*math.pi*t*3/duration)
        values.append(low*pulse)
    # Crossfade the last quarter-second into the start; leave the original source reproducible.
    fade=RATE//4
    for i in range(fade):
        a=i/(fade-1);values[-fade+i]=values[-fade+i]*(1-a)+values[i]*a
    save(name,values,.55)
print(json.dumps(report,indent=2))
