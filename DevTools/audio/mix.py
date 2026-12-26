import sys,subprocess,math,numpy as np
def m(p):
    a=np.fromfile(p,'f4').reshape(-1,2)
    if len(a)==0: return 'empty'
    pk=20*math.log10(abs(a).max()+1e-9)
    r=np.frombuffer(subprocess.run(['ffmpeg','-v','quiet','-f','f32le','-ac','2','-ar','48000','-i',p,'-af','highpass=f=350:p=1,highpass=f=200:p=1,treble=g=4:f=1700:w=0.7','-ac','1','-ar','32000','-f','f32le','-'],capture_output=True).stdout,'f4')
    k=9600; e=np.sort([20*math.log10(np.sqrt((r[i:i+k]**2).mean())+1e-9) for i in range(0,len(r)-k,k//3)])
    q=lambda f:e[int(f*(len(e)-1))]
    return f'{len(a)/48000:5.1f}s quiet {q(.1):6.1f} usual {q(.5):6.1f} loud {q(.9):6.1f} loudest {e[-1]:6.1f} peak {pk:5.1f}'
for d in sys.argv[1:]:
    for n in ('menu','play','busy','pet','win'):
        try: print(d,n,m(f'{d}/{n}.f32'))
        except Exception as x: print(d,n,x)
