import re, gzip, sys
src, out = sys.argv[1], sys.argv[2]
N = 30000
bad_en_sub = ['fuck','shit','cunt','bitch','nigg','whore','slut','faggot','motherf','pussy','asshole','dick']
bad_en = {'ass','cock','bastard','damn','piss','tits','twat','wank','crap','fag','cum','dicks','balls'}
bad_bg_pre = ['еба','ебе','ебан','шиба','шибан','путк','пичк','курв','хуй','педер','мамка','копел','задник','лайн']
frag = {'don','didn','doesn','isn','wasn','couldn','wouldn','shouldn','aren','haven','hasn','weren','ll','ve','re','wouldn','ain','mustn','needn'}
contr = {'don':["don't"],'didn':["didn't"],'doesn':["doesn't"],'isn':["isn't"],'wasn':["wasn't"],'couldn':["couldn't"],
 'wouldn':["wouldn't"],'shouldn':["shouldn't"],'aren':["aren't"],'haven':["haven't"],'hasn':["hasn't"],'weren':["weren't"],
 'it':["it's"],'that':["that's"],'what':["what's"],'let':["let's"],'there':["there's"],'he':["he's"],'she':["she's"],
 'you':["you're","you'll","you've"],'we':["we're","we'll"],'they':["they're"],'can':["can't"],'won':["won't"],'i':["i'm","i'll","i've","i'd"]}
lang = 'bg' if '/bg_' in src or src.startswith('bg') else 'en'
rx = re.compile(r"^[а-яѝ]+$" if lang=='bg' else r"^[a-z]+$")
words=[]; seen=set()
def add(w):
    if w not in seen: seen.add(w); words.append(w)
for line in open(src, encoding='utf-8'):
    w = line.split()[0].lower()
    if lang=='en':
        if w in contr:
            if w not in frag and rx.match(w) and len(w)>=2: add(w)
            for c in contr[w]: add(c)
            continue
        if w in frag or not rx.match(w) or len(w)<2: continue
        if w in bad_en or any(b in w for b in bad_en_sub): continue
    else:
        if not rx.match(w) or len(w)<2: continue
        if any(w.startswith(b) for b in bad_bg_pre): continue
    add(w)
    if len(words)>=N: break
with gzip.open(out,'wb',9) as f: f.write('\n'.join(words).encode('utf-8'))
print(lang, len(words), words[:12])
