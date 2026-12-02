"""Deterministic, original synthesized P9 sounds; Python standard library only."""
import math, random, wave, struct
from pathlib import Path
out=Path(__file__).resolve().parents[1]/'Data'/'Audio';out.mkdir(exist_ok=True)
sr=22050

def save(name,seconds,kind):
 rng=random.Random(913+kind); channels=2 if kind==0 else 1;n=int(seconds*sr);data=[];lo=[0.,0.];slow=[0.,0.]
 for i in range(n):
  t=i/sr;frame=[]
  for c in range(channels):
   noise=rng.uniform(-1,1);lo[c]+=.055*(noise-lo[c]);slow[c]+=.006*(noise-slow[c])
   if kind==0:
    env=.45+.32*math.sin(2*math.pi*t/8+c*.35)+.16*math.sin(2*math.pi*t/6)
    value=(lo[c]*.8+slow[c])*env
   elif kind==1: value=(noise*.5+math.sin(2*math.pi*1400*t)*.3)*(math.exp(-t*100)+.6*math.exp(-abs(t-.045)*170))
   elif kind==2: value=lo[c]*math.sin(math.pi*t/seconds)**2
   elif kind==3: value=(math.sin(2*math.pi*640*t)*.35+math.sin(2*math.pi*1130*t)*.15+lo[c])*math.exp(-t*25)
   elif kind==4: value=(noise-lo[c])*.25*(math.sin(math.pi*t/seconds)**2)*(0.6+.4*math.sin(t*95)**2)
   else: value=(lo[c]+.10*math.sin(2*math.pi*(280*t-120*t*t)))*math.sin(math.pi*t/seconds)**2
   if kind: value*=min(1,t/.003,(seconds-t)/.01)
   frame.append(value)
  data.append(frame)
 if kind==0:
  # Overlap the loop's tail into its beginning; preserve stereo and remove the seam.
  fade=int(.35*sr)
  for i in range(fade):
   q=i/fade
   for c in range(channels):data[i][c]=data[n-fade+i][c]*(1-q)+data[i][c]*q
  data=data[:-fade]
 peak=max(abs(v) for f in data for v in f);gain=(.65 if kind==0 else .55)/peak
 with wave.open(str(out/(name+'.wav')),'wb') as w:
  w.setparams((channels,2,sr,0,'NONE','not compressed'))
  w.writeframes(b''.join(struct.pack('<h',round(v*gain*32767)) for f in data for v in f))
 print(name,len(data)/sr,channels,'peak',round(peak*gain,3))
for args in [('Sea',24,0),('Lens',.12,1),('Throw',.58,2),('Catch',.22,3),('Paper',.28,4),('Surface',.55,5)]:save(*args)
