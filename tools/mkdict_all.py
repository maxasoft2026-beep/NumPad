# Речници за всички езици на NumPad 2.6.0 от FrequencyWords (Hermit Dave, CC BY-SA 4.0), файлове <език>_50k.txt.
# python -X utf8 mkdict_all.py <папка със свалените списъци> <папка на проекта>
# Българският и английският стъпват на готовите words/words_bg.gz / words_en.gz; в тях се връщат само махнатите ругатни.
# Ред в речника = дума, по честота; "!" отпред = ругатня (предлага се само с настройката "Предлагай и ругатни").
import re, gzip, sys, os, collections
SRC, OUT = sys.argv[1], sys.argv[2]
N = 30000
AZ = 'abcdefghijklmnopqrstuvwxyz'
ABC = {'de':AZ+'äöüß','fr':AZ+'àâæçéèêëîïôœùûüÿ','es':AZ+'áéíñóúü','it':AZ+'àèéìíîòóùú','pt':AZ+'áâãàçéêíóôõú','pt_br':AZ+'áâãàçéêíóôõúü',
 'nl':AZ+'áàâäéèêëíïóôöúûü','sv':AZ+'åäöé','no':AZ+'æøåéèêóòôà','da':AZ+'æøåé','fi':AZ+'äöåšž','is':AZ+'áðéíóúýþæö',
 'pl':'abcdefghijklmnoprstuwyzvxq'+'ąćęłńóśźż','cs':AZ+'áčďéěíňóřšťúůýž','sk':AZ+'áäčďéíĺľňóôŕšťúýž','hu':AZ+'áéíóöőúüű',
 'sl':AZ+'čšž','ro':AZ+'ăâîșț','el':'αβγδεζηθικλμνξοπρσςτυφχψωάέήίόύώϊϋΐΰ','sr_latn':'abcdefghijklmnoprstuvzčćđšž','hr':'abcdefghijklmnoprstuvzčćđšž',
 'bs':'abcdefghijklmnoprstuvzčćđšž','sr':'абвгдђежзијклљмнњопрстћуфхцчџш','mk':'абвгдѓежзѕијклљмнњопрстќуфхцчџшѐѝ','sq':AZ+'çë',
 'tr':'abcçdefgğhıijklmnoöprsştuüvyzâîû','et':AZ+'äõöüšž','lv':'abcdefghijklmnoprstuvzāčēģīķļņšūž','lt':'abcdefghijklmnoprstuvyząčęėįšųūž',
 'ru':'абвгдеёжзийклмнопрстуфхцчшщъыьэюя','bg':'абвгдежзийклмнопрстуфхцчшщъьюяѝ','en':AZ}
FIX = {'is':{'đ':'ð','ū':'þ'},'ro':{'ş':'ș','ţ':'ț','ã':'ă','þ':'ț','º':'ș','ª':'ș'},'hu':{'õ':'ő','û':'ű'},'nl':{'ĳ':'ij'},'tr':{'i̇':'i','İ':'i'}}
# ругатни: цели думи (със звезда = начало на дума)
RUDE = {
'bg':'еба* ебе* еби* ебл* ебн* ебъ* наеб* заеб* изеб* уеб* доеб* прееб* отеб* поеб* разъеб* разеб* проеб* ебан* шиба* шибн* путк* пичка пички пичко пичката пичкат* курв* хуй* хуя хуе* педера* педал педали педалск* копеле* копелд* задник* лайн* мамка* гъз гъза гъзове гъзът духач* кур курът кура',
'en':'*fuck* shit* bullshit* horseshit* *cunt* bitch* nigg* whore* slut* faggot* fag fags *pussy pussies asshole* arsehole* dick dicks dickhead* ass asses jackass* dumbass* cock cocks cocksuck* bastard* damn* goddamn* piss pissed pissing tits twat* wank* crap crappy cum prick* retard retards',
'de':'fick* gefickt verfick* scheiß* scheiss* beschissen* *scheiße arsch* *arschloch* fotze* hure huren hurensohn* nutte* wichs* schlampe* schwanz schwänze schwuchtel* miststück* pisser* verpiss* möse titten bastard* kacke',
'fr':'putain* pute putes merde* merdi* emmerd* encul* connard* connass* salope* salaud* bite bites couille* chier chié chiant* nique* niqu* foutre enfoiré* bordel pédé* bâtard* conne con cons cul culs',
'es':'puta* puto* hijoputa* joder* jodi* joda* jode* jódete mierda* coño* cabrón cabron* cabrones polla pollas gilipoll* maricón maricon* marica* follar* folla* follando chinga* pendej* verga vergas culo culos zorra zorras cojones capullo*',
'it':'cazz* incazz* vaffanculo fanculo merd* stronz* puttan* troia troie culo culi coglion* fott* fottut* minchia* figa fica bastard* frocio froci scopare scopat* pompino* zoccol*',
'pt':'foda* foder* fodi* fode* fodid* merda* caralho* puta* puto* porra* cona conas cabrão cabrões caraças paneleiro* cu cus picha piça buceta* boceta*',
'pt_br':'foda* foder* fodi* fode* fodid* merda* caralho* puta* puto* porra* buceta* boceta* viado* veado* cu cus arrombad* cacete* bicha bichas babaca* piroca* punheta*',
'nl':'kut kutten kutwijf* kloot* klote* godverdomme gvd verdomme neuk* geneukt hoer hoeren lul lullen eikel* kanker* tering* klootzak* flikker* mietje* shit stront trut trutten reet teef',
'sv':'fan fitta* fitt* hora horor horunge* jävl* jävel* kuk kuken kukar knull* skit skiten skitstövel* bög bögar bögjävel* röv röven rövhål* helvete* pissa slampa*',
'no':'faen* jævl* jævel* fitte* hore horer horunge* kuk kuken pikk pikken pule* knull* dritt* drittsekk* rasshøl* ræv ræva rævhøl* soper* helvete* satan*',
'da':'fanden* kraftedeme kusse* fisse* luder* kneppe* kneppet pik pikken pikke røv røven røvhul* lort lorte* skid skide* bøsse* satan* helvede* sgu',
'fi':'vittu* vitu* vitut* perkele* saatana* paska* helvet* huora* kyrpä* kulli* mulkku* mulkv* pillu* perse perseen persreikä* nussi* runkkari* homo homot jumalauta',
'is':'fjandinn* andskot* helvít* djöful* fokk* skít* drullu* tík tíkin tíkar* hóra hóru* mella mellu* kunta kuntu* píka píku* rass rassgat* tussa tussu* ríða typpi',
'pl':'kurw* wkurw* skurw* *pierdol* *pierdal* pierdal* jeb* zajeb* wyjeb* pojeb* ujeb* odjeb* rozjeb* przejeb* chuj* huj* cip* pizd* dup* gówn* sukinsyn* suka suki dziwk* fiut* kutas* pedał pedały spierd* zasran* gnoj*',
'cs':'kurv* píč* pič* kokot* čurák* čurac* mrd* zmrd* jeb* zajeb* vyjeb* hovn* prdel* sra* posra* zasra* nasra* šuk* kunda kundy děvk* buzerant* buzna hajzl* sviňa parchant* zkurv* pizd*',
'sk':'kurv* skurv* piča piče piču pičo* kokot* čurák* jeb* zajeb* vyjeb* pojeb* hovn* sra* posra* zasra* šuk* riť riti kunda dev­k* buzerant* pizd* mrdk* hajzel* hajzl*',
'hu':'bassz* baszd* basz* baszni* baszott* megbasz* elbasz* kibasz* felbasz* picsa* picsá* pics* fasz* geci* gecik* kurva* kurvá* szar szart szarok* szaros* szarság* pina piná* segg* ribanc* buzi* köcsög* rohadék* kurafi*',
'sl':'kurb* kurc* kurac* pizd* pička pičk* jeb* zajeb* fuk* pofuk* sran* sere* drek* rit riti kreten* peder* usran*',
'ro':'pula pulă pulii pulei puli pizda pizdă pizd* fut fute* futu* fută* futut* căcat* cacat* rahat* curv* târf* muie muist* cur curul curu labă labagi* bulangi* poponar* jigodie*',
'el':'γαμ* γάμησ* γάμα* μαλάκ* μαλακ* μουνί* μουνι* μούνια πούτσ* πουτσ* σκατ* σκατά πουτάν* πουταν* πούστ* πουστ* κώλο* κωλο* κώλου καριόλ* καριολ* αρχίδι* αρχιδι* καύλα* ψωλή*',
'sr_latn':'jeb* zajeb* sjeb* ujeb* odjeb* najeb* izjeb* razjeb* pojeb* kurv* kurac* kurc* kurč* pičk* pizd* sranj* govn* drkad* drka* peder* guzic* dupe dupeta šupak* šupč* sere* usra* posra* karanj* fuks*',
'mk':'еба* ебе* еби* заеб* наеб* уеб* отеб* прееб* изеб* разеб* поеб* курва* курв* кур курот курец* курч* пичка* пичк* гомн* гомна* срање* сере сереш серат серам серко* посра* усра* педер* копиле* газ газот мрш',
'sq':'kurv* pidh* kar kari karin qi qifsh* qiu qir* mut muti mutin byth* rrospi* lavir* pederast* bythqir* dreq* bole bolet',
'tr':'sik* siktir* amcık* amına amk amına* orospu* piç piçi piçler* göt götü götün götüne götünü götünde götlek* yarrak* yarak* bok boku boktan* kahpe* ibne* puşt* sürtük* kaltak* pezevenk* sıç* taşak*',
'et':'kurat* perse persse* perses* vitt* vitu* türa* munn munni* keppi* nikku* nikku hoor hoora* lits litsi* sitt sita* sitane* pask* pede peded lita',
'lv':'pist* piz* dirs* mauk* kuce kuces kuci sūd* pimp* kroplis* pisi* pis* jobt* jobn* bļa* bļaģ* pediņ* peža* peža mēsls stulbeņ*',
'lt':'šūd* subin* kekš* kalė kalės kalių kalę pyz* piz* bybi* bybys* pist* krušt* šik* apšik* užpis* pisk* myž* blet* bled* pyderas* pederast* šliundr* rup*',
'ru':'бля* хуй* хуя* хуе* хуё* хуи* нахуй* нихуя* охуе* охуи* пизд* спизд* распизд* опизд* еба* ёба* еби* ебу* ебе* ёб* ебл* ебн* заеб* заёб* выеб* наеб* наёб* уеб* уёб* отъеб* объеб* доеб* разъеб* проеб* поеб* съеб* сук сука суки суке суку сукой сучк* сукин* мудак* мудил* муда* гандон* гондон* залуп* говн* дерьм* жоп* шлюх* пидор* пидар* педик* педераст* срать сран* засран* насрать обосра* манда* дроч*',
}
RUDE['hr'] = RUDE['bs'] = RUDE['sr_latn']
SAFE = {'et':r'^(türann)','mk':r'^(сериј|сериоз|сервис|сервер|сермиј|серум|сержант|серенад|серен|сертиф|серв|посрам)','sl':r'^(fukuš|sereni|seren[aei])','lv':r'^(pisto|pistā|pista|sūdz)','lt':r'^(dulkė|dulki|dulkės|rup|pistolet|šikšn)',
 'pl':r'^(cipr|dupl|jebus)','cs':r'^(sraz|srazi|sraž|šukl|sran$|srand|srab)','sk':r'^(sraz|sraž|sranda|srand)','sq':r'^(qira|qiri|qirj|dreqit)','et':r'^(paska|kurati(?!v))$',
 'hu':r'^(picsá$|baszk|basszus|basszák)','sr_latn':r'^(pederi|serenad|serez|seren|serel$|posram)','hr':r'^(serenad|seren|posram)','bs':r'^(serenad|seren|posram)','tr':r'^(sikl|sikk|lanetl|taşakl|sıçra|sıçan)','es':r'^(putat|folla[jt]|follet|maricela)',
 'fr':r'^(merdin$)','it':r'^(pompinoo)','nl':r'^(kankerp|kankero|kankerb|kloot$|eikels?$)','no':r'^(satans?$|sopere$)','bg':r'^(курвоаз|хуе[йрсв]|уебс|уебъ|лайнъ|лайнъл)','ru':r'^(муда$|мандар|мандал|мандат|пизанск)','ro':r'^(futuna|futur)','fi':r'^(homoge|kulli$)','da':r'^(satanisk|bøssed)','sv':r'^(fan$)',
 'el':r'^(γαμπρ|γαμήλι|γαμικ|κωλον|κωλοβ|κωλύ|μαλακ[όάήώέ]|γαμο$|γαμίδ)','de':r'^$','en':r'^(damnation|prickl|pricke|pricki|damnab)','pt':r'^(putativ)','pt_br':r'^(putativ|veado)'}
def rude_rx(l):
    p = [re.escape(w.replace('\u00ad','')).replace(r'\*', '.*') for w in RUDE[l].split()]
    return re.compile('^(?:' + '|'.join(p) + ')$')
def load(l):
    c = collections.Counter()
    for line in open(f'{SRC}/{l}_50k.txt', encoding='utf-8'):
        a = line.split()
        if len(a) != 2: continue
        w = a[0]
        for x, y in FIX.get(l, {}).items(): w = w.replace(x, y)
        c[w.lower()] += int(a[1])
    return c
LAT = [('dž','џ'),('lj','љ'),('nj','њ')] + list(zip('abvgdđežzijklmnoprstćufhcčš','абвгдђежзијклмнопрстћуфхцчш'))
def cyr(w):
    for a, b in LAT: w = w.replace(a, b)
    return w
def lat(w):
    for a, b in LAT: w = w.replace(b, a)
    return w
def write(l, words, res):
    with open(f'{OUT}/words/words_{l}.gz', 'wb') as raw:
        with gzip.GzipFile('', 'wb', 9, raw, mtime=0) as f: f.write('\n'.join(words).encode('utf-8'))
    bad = [w[1:] for w in words if w[0] == '!']
    res.append(os.path.getsize(f'{OUT}/words/words_{l}.gz'))
    print(f'{l:8}{len(words):6} {res[-1]//1024:4} KB  {" ".join(words[:7])} | ругатни {len(bad)}: {" ".join(bad)}')
res = []
def is_rude(l):
    r = rude_rx(l); s = re.compile(SAFE.get(l, r'^$'))
    return lambda w: bool(r.match(w)) and not s.match(w)
for l in ('bg', 'en'):
    old = [w.lstrip('!') for w in gzip.open(f'{OUT}/words/words_{l}.gz').read().decode('utf-8').split('\n')]
    rude = is_rude(l); have = {w.lower() for w in old}; rx = re.compile(f'^[{ABC[l]}]{{2,}}$')
    order = [w for w, _ in load(l).most_common()]; rank = {w: i for i, w in enumerate(order)}
    out = [('!' + w if rude(w.lower()) else w) for w in old]
    # всяка върната дума отива до мястото си по честота
    for n, w in enumerate([w for w in order if rx.match(w) and w not in have and rude(w)]): out.insert(min(len(out), rank[w] + n), '!' + w)
    write(l, out, res)
src = {l: load(l) for l in ABC if l not in ('bg', 'en', 'sr', 'sr_latn')}
sr = load('sr'); src['sr_latn'] = collections.Counter(); src['sr'] = collections.Counter()
for w, c in sr.items():
    if re.match('^[а-џ]+$', w): src['sr'][w] += c; src['sr_latn'][lat(w)] += c
    elif re.match(f'^[{ABC["sr_latn"]}]+$', w): src['sr_latn'][w] += c; src['sr'][cyr(w)] += c
for l in ABC:
    if l in ('bg', 'en'): continue
    rx = re.compile(f"^[{ABC[l]}]+(?:'[{ABC[l]}]+)?$"); base = 'sr_latn' if l == 'sr' else l; rude = is_rude(base)
    out = []
    for w, _ in src[l].most_common():
        if len(w) < 2 or not rx.match(w): continue
        out.append('!' + w if rude(lat(w) if l == 'sr' else w) else w)
        if len(out) >= N: break
    write(l, out, res)
print('общо KB', sum(res)//1024, 'езици', len(res))
