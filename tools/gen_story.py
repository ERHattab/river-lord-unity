import json
C = [
 ("lord","Lord","alparslan","Main hero (internal id alparslan, model alparslan.glb)"),
 ("alden","Alden","","Village elder"),
 ("mira","Mira","","First rescued woman, first worker, inn cook"),
 ("aldric","Aldric","","Wounded knight found at the inn, becomes a hero"),
 ("dorian","Dorian","","Rich merchant guest"),
 ("oswin","Oswin","","Innkeeper"),
 ("perrin","Perrin","","Waiter"),
 ("sable","Sable","","Caretaker of the wounded"),
 ("aric","Aric","","Guest hero who helps at the mid-boss"),
 ("varek","Varek","","Lord of the Wellspring, cuts off the river"),
 ("ulgar","Ulgar","","Alpha Wolf"),
 ("rowan","Rowan","","Boatman, fisher"),
 ("nolan","Nolan","","Woodcutter"),
 ("tamsin","Tamsin","","Miller"),
 ("orin","Orin","","Quarryman"),
 ("talia","Talia","","Storehouse keeper"),
 ("seraphine","Seraphine","","Watchtower archer"),
 ("garin","Garin","","Smith"),
 ("iris","Iris","","Market trader"),
 ("rusk","Rusk","","Bandit Chief"),
 ("dagan","Dagan","","Weir Captain"),
 ("skarn","Skarn","","Pack Leader"),
 ("grimmor","Grimmor","","Iron Fang"),
 ("corvus_vane","Corvus Vane","","Varek's bannerlord"),
 ("nyra","Nyra","","Hero who appears after the water returns"),
 ("guest","Guest","","Inn guest"),
 ("clan_chief","Clan Chief","","Conquest: rival clans"),
 ("castle_lord","Castle Lord","","Conquest: iron castles"),
 ("realm_ruler","Realm Ruler","","Conquest: rival realms"),
 ("ulgar_pack","Wolves","","Wolf pack"),
]
# (speaker, en, tr)
S = {
"opening": [
 ("lord","This place… used to be a river.","Burası… eskiden bir nehirdi."),
 ("alden","Lord! Wolves have overrun the village! To the bridge!","Lord! Kurtlar köyü bastı! Köprüye!"),
 ("lord","Get behind me. No one on this bank will stand alone.","Arkama geçin. Kimse bu kıyıda yalnız kalmayacak."),
 ("alden","The water pulled back in a single night. Someone upstream is cutting off the river. And the wolves are fleeing from them.","Su bir gecede çekildi. Biri yukarıda nehri kesiyor. Kurtlar da ondan kaçıyor."),
 ("mira","Water… a little water…","Su… biraz su…"),
 ("alden","Take her water and bread. The inn is half ruined, but its hearth still burns.","Ona su ve ekmek götür. Han yarı yıkık ama ocağı hâlâ yanar."),
 ("mira","Thank you, Lord. I am yours to command. If we repair the inn, those who fled will come back.","Teşekkür ederim, Lord. Sana bağlıyım. Hanı onarırsak kaçanlar geri döner."),
],
"first_rescues": [
 ("rowan","Help! My boat is stuck in the mud!","Yardım edin! Kayığım çamura saplandı!"),
 ("lord","Give me your hand. The bank is close.","Elini ver. Kıyı yakın."),
 ("rowan","You pulled me from the water, Lord. My net is on your bank, and my life is at your side.","Beni sudan çıkardın, Lord. Ağım senin kıyında, ömrüm senin yanında."),
 ("nolan","I have an axe, but no strength left to cut.","Baltam var ama kesecek güç kalmadı."),
 ("lord","There is bread at the inn. Come.","Handa ekmek var. Gel."),
 ("nolan","My belly is full. This forest will be cut for you from now on.","Karnım doydu. Bu orman artık senin için kesilir."),
 ("perrin","The road was closed. I have been walking for three days.","Yol kapalıydı, üç gündür yürüyorum."),
 ("perrin","I will carry the tables, Lord. I am at your service.","Masaları ben taşırım, Lord. Emrindeyim."),
],
"building_repairs": [
 ("rowan","The pier is rotten and the nets are torn. Let us tie them up once more.","İskele çürük, ağlar yırtık. Bir kez daha bağlayalım.","driftnet_fishery"),
 ("nolan","The axes are rusty, but the trees still stand.","Baltalar paslı ama ağaçlar hâlâ ayakta.","timber_camp"),
 ("tamsin","The mill stood without water. It will turn by hand, as long as there is bread.","Değirmen susuz durdu. Elle de döner, yeter ki ekmek olsun.","millhouse"),
 ("alden","The well has run dry, but its bottom is still cool. Let us dig.","Kuyu kurudu ama dibi hâlâ serin. Kazalım.","clearwell"),
 ("orin","The stone is here. We will raise the weirs with this stone too.","Taş burada. Bentleri de bu taşla kaldırırız.","stone_quarry"),
 ("talia","What we have not counted is not ours. I will count it.","Saymadığımız şey bizim değildir. Ben sayarım.","storehouse"),
 ("seraphine","The wolves come down from the hill. If the tower is not raised, the night will find us.","Kurtlar tepeden iniyor. Kule dikilmezse gece bizi bulur.","watchtower"),
 ("garin","The forge is cold. Light the fire, and I will sharpen your sword.","Ocak soğuk. Ateşi yak, kılıcını ben bilerim.","ironforge"),
 ("aldric","Everyone who can hold a sword gathers here.","Kılıç tutan herkes burada toplanır.","barracks"),
 ("iris","If no trader comes, no gold comes either. Let us set up the stall.","Tüccar gelmezse altın da gelmez. Tezgâhı kuralım.","riverside_market"),
 ("alden","If the gate holds, we sleep easy at night.","Kapı sağlamsa gece rahat uyuruz.","riverwall"),
],
"inn_guests": [
 ("oswin","Welcome, traveler. Your table is ready.","Hoş geldin, yolcu. Masa hazır."),
 ("guest","A fish stew, and make it hot.","Bir balık yahnisi, sıcak olsun."),
 ("dorian","A good inn means a good purse. I saw strange things upstream: stone sluice gates and wolves with bronze collars.","İyi bir han, iyi bir kese demektir. Yukarıda tuhaf şeyler gördüm: taş kapaklar ve bronz tasmalı kurtlar."),
 ("aldric","I cannot lift my sword… but I am still breathing.","Kılıcımı kaldıramıyorum… ama hâlâ nefes alıyorum."),
 ("aldric","You got me back on my feet. My sword is yours, Lord.","Beni ayağa kaldırdın. Kılıcım senindir, Lord."),
 ("guest","Those coming from upstream say the water has a new master.","Yukarıdan gelenler suyun sahibinin değiştiğini söylüyor."),
],
"ulgar_raid": [
 ("seraphine","I can see it from the tower! A great wolf, with the pack behind it!","Kuleden görüyorum! Büyük kurt, yanında sürü!"),
 ("ulgar","(Howl)","(Uluma)"),
 ("lord","Hold the inn door!","Hanın kapısını tutun!"),
 ("varek","The water is mine now.","Su artık benim."),
 ("mira","Lord… watch out…","Lord… dikkat…"),
 ("alden","Mira is hurt. Carry her inside.","Mira yaralandı. Onu içeri taşıyın."),
 ("lord","I will follow its trail. This river will flow again.","İzini süreceğim. Bu nehir geri akacak."),
],
"conquest": [
 ("clan_chief","Your water is yours, and ours is ours.","Suyunuz size, bizimki bize."),
 ("lord","If the water is shared, no one goes thirsty.","Su paylaşılırsa kimse susuz kalmaz."),
 ("castle_lord","My iron gate does not open.","Demir kapım açılmaz."),
 ("realm_ruler","Varek has fallen, but that does not make the river yours.","Varek düştü diye nehir senin olmaz."),
],
}
B = {
 "rusk": ([("rusk","This riverbed is ours now, stranger.","Bu yatak artık bizim, yabancı."),("lord","The riverbed is not yours. The river belongs to everyone.","Yatak sizin değil. Nehir herkesin.")],
           [("rusk","The barrels… Varek sent them…","Fıçıları… Varek gönderdi…")]),
 "dagan": ([("dagan","These weirs belong to Varek.","Bu bentler Varek'indir.")],
            [("dagan","The collars… the mark of the Wellspring…","Tasmalar… kaynağın işareti…")]),
 "skarn": ([("aric","Leave this one to me!","Bunu bana bırakın!"),("skarn","The pack is hungry. The pack takes.","Sürü aç. Sürü alır.")],
            [("skarn","(The pack flees toward the Wellspring.)","(Sürü kaynağa doğru kaçar)")]),
 "grimmor": ([("grimmor","Iron fang, dry bone.","Demir diş, kuru kemik.")],
              [("grimmor","The scales… measure the water… Varek measures it…","Terazi… suyu ölçer… Varek ölçer…")]),
 "corvus_vane": ([("corvus_vane","The banner of the Wellspring flies here.","Kaynağın sancağı burada dalgalanır.")],
                  [("corvus_vane","The gate… beyond it…","Kapı… ardında…")]),
 "varek": ([("varek","I cut off this water. I will open it.","Bu suyu ben kestim. Ben açarım."),("lord","You cannot leave others thirsty to protect your own people.","Kendi halkını korumak için başkasını susuz bırakamazsın.")],
            [("varek","Perhaps… there is enough water for both banks.","Belki… su iki kıyıya da yeter."),("nyra","The river has woken. The road is long, Lord.","Nehir uyandı. Yol uzun, Lord.")]),
}
BOSSNAME = {"rusk":"Rusk, Bandit Chief","dagan":"Dagan, Weir Captain","skarn":"Skarn, Pack Leader","grimmor":"Grimmor, Iron Fang","corvus_vane":"Corvus Vane, Bannerlord","varek":"Varek, Lord of the Wellspring"}
REGION = {"rusk":"Highwater Road","dagan":"Broken Weirs","skarn":"Reedsea","grimmor":"Stone Gorge","corvus_vane":"Mistgate","varek":"Wellspring"}

def lines(seq):
    out=[]
    for i,t in enumerate(seq):
        d={"speakerId":t[0],"lineEn":t[1],"lineTr":t[2]}
        if len(t)>3: d["buildingId"]=t[3]
        out.append(d)
    return out

stages = [
 {"id":"opening_night_farroad","titleEn":"Night, Farroad","note":"The Lord comes on foot along the far road and sees the dry riverbed. No mounts."},
 {"id":"opening_wolf_raid","titleEn":"Wolf raid","note":"Short bridge fight; the player presses only the single skill button."},
 {"id":"opening_wounded_elder","titleEn":"Wounded elder","note":"Alden"},
 {"id":"opening_wounded_mira","titleEn":"Wounded woman","note":"First quest: bring Mira water and bread. The half-ruined Riverhold Inn opens."},
 {"id":"opening_first_worker","titleEn":"First worker","note":"Mira becomes the first worker. Control passes to the player on the dry bank."},
]
scenes=[]
scenes.append({"id":"opening","kind":"opening","titleEn":"The Withered River","advanceOnTapOnly":True,"allowSkip":False,"tapHintEn":"Tap to continue","tapHintTr":"Devam etmek için dokun","approxSeconds":60,"stages":stages,"lines":lines(S["opening"])})
for k,title in [("first_rescues","First rescues"),("building_repairs","Building repairs"),("inn_guests","Inn guests"),("ulgar_raid","Ulgar raid (Inn Lv.4)"),("conquest","Conquest")]:
    scenes.append({"id":k,"kind":"dialogue","titleEn":title,"advanceOnTapOnly":True,"allowSkip":False,"lines":lines(S[k])})
for b,(intro,outro) in B.items():
    scenes.append({"id":"battle_intro_"+b,"kind":"battle_intro","bossId":b,"titleEn":BOSSNAME[b]+" — "+REGION[b],"advanceOnTapOnly":True,"allowSkip":False,"lines":lines(intro)})
    scenes.append({"id":"battle_outro_"+b,"kind":"battle_outro","bossId":b,"titleEn":BOSSNAME[b]+" — defeated","advanceOnTapOnly":True,"allowSkip":False,"lines":lines(outro)})
# Ulgar raid doubles as chapter 1 boss intro/outro
scenes.append({"id":"battle_intro_ulgar","kind":"battle_intro","bossId":"ulgar","titleEn":"Ulgar, Alpha Wolf — Riverhold","advanceOnTapOnly":True,"allowSkip":False,"lines":lines(S["ulgar_raid"][:3])})
scenes.append({"id":"battle_outro_ulgar","kind":"battle_outro","bossId":"ulgar","titleEn":"Ulgar, Alpha Wolf — defeated","advanceOnTapOnly":True,"allowSkip":False,"lines":lines(S["ulgar_raid"][3:])})

data={"storyId":"the_withered_river","titleEn":"The Withered River","defaultLanguage":"en",
 "mainHeroId":"alparslan","mainHeroDisplayName":"Lord","mainHeroModel":"alparslan.glb",
 "characters":[{"id":c[0],"name":c[1],"heroId":c[2],"role":c[3]} for c in C],
 "scenes":scenes}
json.dump(data,open('/workspace/river-lord-gdd-code/Assets/_Project/Resources/RiverLord/story_withered_river.json','w'),ensure_ascii=False,indent=1)
print(len(scenes), sum(len(s['lines']) for s in scenes))
