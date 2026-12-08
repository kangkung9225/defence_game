import numpy as np, soundfile as sf, shutil, pathlib, zipfile
from scipy.signal import butter,sosfilt
p=pathlib.Path('/mnt/data/audioA'); src=p.parent/'audio_test'; sr=44100; rng=np.random.default_rng(32)
for f in src.glob('*'):
 if f.suffix in ('.wav','.ogg'): shutil.copy(f,p/f.name)
def t(d): return np.arange(round(sr*d))/sr
def tone(d,f,dec=5,end=None):
 x=t(d); phase=2*np.pi*(f*x+((end or f)-f)*x*x/(2*d)); return np.sin(phase)*np.exp(-dec*x)
def bell(d,f): return sum(a*tone(d,f*r,k) for a,r,k in [(1,1,6),(.25,2.01,10),(.13,3.97,15)])
def noise(d,lo,hi): return sosfilt(butter(2,[lo,hi],fs=sr,btype='bandpass',output='sos'),rng.normal(size=len(t(d))))
def mix(d,events):
 y=np.zeros(len(t(d)))
 for start,a in events:
  i=round(start*sr); n=min(len(a),len(y)-i); y[i:i+n]+=a[:n]
 return y
def save(name,y):
 n=min(400,len(y)); y[-n:]*=np.linspace(1,0,n); y*=.75/max(abs(y)); sf.write(p/(name+'.wav'),y,sr,subtype='PCM_16')
save('base.ally.danger',mix(1.6,[(0,bell(.8,330)),(.65,bell(.85,294)),(0,.25*tone(1.6,85,1)*(.6+.4*np.cos(2*np.pi*3*t(1.6))))]))
save('ui.reject',tone(.2,180,22,100)+.3*noise(.2,200,1000)*np.exp(-35*t(.2)))
save('economy.emitter.done',mix(.85,[(0,bell(.5,440)),(.12,bell(.55,554)),(.25,bell(.6,659))]))
save('draft.open',mix(.8,[(0,.4*noise(.65,900,4200)*np.sin(np.pi*t(.65)/.65)**2)]+[(i*.065,.5*bell(.4,f)) for i,f in enumerate([440,554,659,880,988])]))
save('escort.ready',mix(.8,[(0,bell(.45,740)),(.17,bell(.6,988))]))
save('escort.depart',mix(1,[(i*.19,.6*tone(.18,95+i*12,22,55)+.6*noise(.18,120,1600)*np.exp(-25*t(.18))) for i in range(5)]))
save('escort.rescued',mix(1.6,[(i*.22,bell(.8,f)) for i,f in enumerate([392,494,587,784])]+[(.66,.35*bell(.9,494))]))
save('escort.lost',mix(1.5,[(i*.3,bell(.85,f)) for i,f in enumerate([440,349,262])]))
save('escort.lantern',mix(.9,[(0,.5*noise(.18,500,4000)*np.exp(-20*t(.18))),(.08,.5*noise(.82,400,2800)*np.sin(np.pi*t(.82)/.82)**2),(.1,bell(.8,660))]))
save('ability.use',mix(.95,[(0,.6*tone(.4,150,0,650)*np.sin(np.pi*t(.4)/.8)),(.35,bell(.6,523)),(.35,.7*noise(.6,250,3500)*np.exp(-8*t(.6))),(.4,.4*bell(.55,784))]))
notes='Prototype A — GPT-6.2 / Python NumPy SciPy SoundFile. Eight existing test assets reused; ten new effects synthesized from oscillators and filtered noise. No external samples used for new effects. Source instructions: project sound brief. New effect recipes are in make.py. Listening and engine loop validation not performed.\n'
if (src/'production.txt').exists(): notes+='\nPrevious asset production record:\n'+(src/'production.txt').read_text()
for f in sorted(p.glob('*.wav')):
 y,s=sf.read(f); assert s==44100 and y.ndim==1 and sf.info(f).subtype=='PCM_16' and max(abs(y))<=10**(-1/20); notes+=f'\n{f.name}: {len(y)/s:.3f}s, peak {20*np.log10(max(abs(y))):.2f} dBFS'
assert len(list(p.glob('*.wav')))==17
notes+='\n'+str(sf.info(p/'bgm.battle.ogg'))
(p/'production.txt').write_text(notes)
with zipfile.ZipFile(p.parent/'prototype_audio_A.zip','w',zipfile.ZIP_DEFLATED) as z:
 for f in sorted(p.iterdir()): z.write(f,f.name)
print(notes[-1800:]); print((p.parent/'prototype_audio_A.zip').stat().st_size)
