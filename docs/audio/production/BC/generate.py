import numpy as np, soundfile as sf
from scipy.signal import butter,sosfilt
from pathlib import Path
P=Path(__file__).parent; sr=44100; rng=np.random.default_rng(412)
def time(d): return np.arange(round(d*sr))/sr
def sweep(t,a,b): return np.sin(2*np.pi*(a*t+(b-a)*t*t/(2*len(t)/sr)))
def noise(t,lo,hi): return sosfilt(butter(2,[lo,hi],fs=sr,btype='bandpass',output='sos'),rng.normal(size=len(t)))
def save(name,x):
 x=x.copy(); x[-min(441,len(x)):]*=np.linspace(1,0,min(441,len(x))); x*=.82/max(np.max(np.abs(x)),1e-9); sf.write(P/'B'/f'{name}.wav',x,sr,subtype='PCM_16')
for i in range(1,4):
 t=time(.22+i*.015); save(f'unit.attack_{i:02}',(.8*noise(t,700,5500)+.22*sweep(t,1900+i*130,350))*np.exp(-t*19))
 t=time(.18+i*.012); save(f'unit.hit_{i:02}',(.7*sweep(t,190+i*20,65)*np.exp(-t*38)+.45*noise(t,400,3800)*np.exp(-t*45)+.2*np.sin(2*np.pi*(850+i*110)*t)*np.exp(-t*24)))
for i in range(1,3):
 t=time(.48+i*.035); save(f'unit.die_{i:02}',(.55*sweep(t,680+i*70,100)+.25*noise(t,350,2700)+.15*sweep(t,1300,420))*np.exp(-t*8))
t=time(1.5); f=146.83; env=np.minimum(t/.06,1)*np.minimum((1.5-t)/.3,1); save('wave.start',env*(sum(np.sin(2*np.pi*f*k*t+.15*np.sin(2*np.pi*5*t))/k**1.3 for k in range(1,7))*.4+.12*noise(t,300,1800)))
t=time(.5); save('economy.emitter.craft',(.6*sweep(t,110,330)+.25*sweep(t,220,660))*np.sin(np.pi*t/.5)**.7)
for name,a,b in [('ui.back',650,310),('ui.tab',480,780)]:
 t=time(.1); save(name,(sweep(t,a,b)+.18*noise(t,1000,3500))*np.exp(-t*48))
# Original chord progressions, circular placement for loop tails.
def music(name,bpm,bars,chords,melody,ending=False):
 beat=60/bpm; n=round(bars*4*beat*sr); x=np.zeros((n,2),np.float32)
 def note(start,d,m,amp,pan,kind):
  t=time(d); f=440*2**((m-69)/12); phase=2*np.pi*f*t
  if kind=='pad': y=(np.sin(phase)+.22*np.sin(phase*2)+.12*np.sin(phase*3))*np.minimum(t/.35,1)*np.minimum((d-t)/.55,1)
  else: y=(np.sin(phase)+.27*np.sin(phase*2.002)+.12*np.sin(phase*3.01))*np.minimum(t/.012,1)*np.exp(-t/(d*.29))*np.minimum((d-t)/.08,1)
  idx=(round(start*sr)+np.arange(len(t)))%n; x[idx,0]+=amp*y*np.sqrt(1-pan); x[idx,1]+=amp*y*np.sqrt(pan)
 for b in range(bars):
  c=chords[b%len(chords)]; s=b*4*beat
  for j,m in enumerate(c): note(s,4*beat,m,.075,.25+j*.23,'pad')
  for j in range(4): note(s+j*beat,beat*1.2,c[j%len(c)]+(12 if j%2 else 0),.09,.25 if j%2 else .7,'bell')
  for j,m in enumerate(melody[b%len(melody)]):
   if m: note(s+j*beat,beat*1.65,m,.12,.55,'bell')
  note(s,beat*3,c[0]-12,.10,.5,'pad')
 if ending:
  fade=round(3*sr); x[-fade:]*=np.linspace(1,0,fade)[:,None]; x[:2205]*=np.linspace(0,1,2205)[:,None]
 x*=.72/np.max(np.abs(x)); sf.write(P/'C'/f'{name}.wav',x,sr,subtype='PCM_16')
music('bgm.title',80,40,[[60,64,67],[57,60,64],[53,57,60],[55,59,62]],[[72,76,79,0],[76,72,69,0],[69,72,77,76],[74,71,67,0]])
music('bgm.story',72,32,[[57,60,64],[53,57,60],[62,65,69],[64,67,71]],[[69,0,72,71],[69,0,65,0],[74,72,69,0],[71,0,67,0]])
music('bgm.ending',84,40,[[60,64,67],[55,59,62],[57,60,64],[53,57,60],[60,64,67],[53,57,60],[55,59,62],[60,64,67]],[[76,79,84,0],[83,79,74,0],[76,72,69,0],[77,76,72,0],[79,76,72,0],[69,72,77,0],[74,71,67,0],[72,0,0,0]],True)
