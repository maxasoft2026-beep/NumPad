import re, gzip, sys, collections
S='./'   # папка с dl/bg_50k.txt (FrequencyWords) и leipzig/... (корпусите от Leipzig); резултатът е в work/
N=40000
rx=re.compile(r'^[А-Яа-яЍѝ]+$')
bad=['еба','ебе','ебан','шиба','шибан','путк','пичк','курв','хуй','педер','мамка','копел','задник','лайн']
def load_leipzig(p):
    cnt=collections.Counter(); forms=collections.defaultdict(collections.Counter); total=0
    for line in open(p,encoding='utf-8',errors='ignore'):
        a=line.rstrip('\n').split('\t')
        if len(a)<3: continue
        w=a[1]
        try: c=int(a[2])
        except: continue
        total+=c
        if not rx.match(w) or len(w)<2: continue
        lw=w.lower(); cnt[lw]+=c; forms[lw][w]+=c
    return cnt,forms,total
def load_fw(p):
    cnt=collections.Counter(); total=0
    for line in open(p,encoding='utf-8'):
        w,c=line.split(); c=int(c); total+=c
        if rx.match(w) and len(w)>=2: cnt[w.lower()]+=c
    return cnt,total
sub,ts=load_fw(S+'dl/bg_50k.txt')
news,fn,tn=load_leipzig(S+'leipzig/bul_news_2022_1M/bul_news_2022_1M-words.txt')
wiki,fw,tw=load_leipzig(S+'leipzig/bul_wikipedia_2021_1M/bul_wikipedia_2021_1M-words.txt')
print('tokens',ts,tn,tw)
score=collections.Counter()
for src,tot,wt in ((sub,ts,0.4),(news,tn,0.4),(wiki,tw,0.2)):
    for w,c in src.items(): score[w]+=wt*c*1e6/tot
out=[]; caps=0
for w,s in score.most_common():
    if any(w.startswith(b) for b in bad): continue
    f=collections.Counter(); f.update(fn.get(w,{})); f.update(fw.get(w,{}))
    tot=sum(f.values())
    disp=w
    if tot>=20:
        up=sum(c for x,c in f.items() if x.isupper() and len(x)>1)
        if up>0.5*tot: continue          # съкращения (САЩ, ЕС)
        cap=sum(c for x,c in f.items() if x[0].isupper())
        if cap>0.97*tot: disp=w[0].upper()+w[1:]; caps+=1
    out.append(disp)
    if len(out)>=N: break
with gzip.open(S+'work/words_bg.gz','wb',9) as g: g.write('\n'.join(out).encode('utf-8'))
print(len(out),'caps',caps); print(out[:40]); print([w for w in out if w[0].isupper()][:40])
