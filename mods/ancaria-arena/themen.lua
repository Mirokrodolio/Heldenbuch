local T = {}

local der = {
    schlaechter = {'der Schlächter', 'the Butcher'}, eisern = {'der Eiserne', 'the Iron One'}, narbe = {'mit der Narbe', 'the Scarred'},
    knochen = {'der Knochenbrecher', 'Bonebreaker'}, grausam = {'der Grausame', 'the Cruel'}, hungrig = {'der Hungrige', 'the Hungry'},
    zorn = {'der Zornige', 'the Wrathful'}, uralt = {'der Uralte', 'the Ancient'}, blut = {'der Blutige', 'the Bloody'}, still = {'der Stille', 'the Silent'},
}

T.themen = {
    {id = 'goblins', farbe = 0x7FC24A, bild = 1364, leicht = {76, 128, 118, 76}, schwer = {128, 127, 129, 142}, boss = {128, 142},
        namen = {'Snikk', 'Grizzl', 'Raffzahn', 'Zwackel', 'Mokk'}, beinamen = {der.hungrig, der.narbe, {'der Beutelschneider', 'the Cutpurse'}, der.zorn}},
    {id = 'orks', farbe = 0xC86A32, bild = 1271, leicht = {38, 85, 84}, schwer = {39, 67, 86, 130}, boss = {37, 40},
        namen = {'Grolmak', 'Urghash', 'Thorgul', 'Brakka', 'Morduk'}, beinamen = {der.schlaechter, der.knochen, der.eisern, der.blut}},
    {id = 'untote', farbe = 0x8FB8A8, bild = 1267, leicht = {113, 115, 116, 33, 114}, schwer = {117, 36, 80, 121, 131}, boss = {34, 36},
        namen = {'Malvoris', 'Ossian', 'Vhargul', 'Nekrath', 'Eremon'}, beinamen = {der.uralt, der.still, {'der Grabwächter', 'the Gravekeeper'}, der.eisern}},
    {id = 'spinnen', farbe = 0xB04848, bild = 1799, leicht = {71, 109, 69}, schwer = {99, 234, 236, 235}, boss = {55, 237},
        namen = {'Arachna', 'Skitterra', 'Vexxa', 'Noxara'}, beinamen = {{'die Weberin', 'the Weaver'}, {'die Achtäugige', 'the Eight-Eyed'}, {'die Giftige', 'the Venomous'}}},
    {id = 'tiere', farbe = 0xC8A878, bild = 1394, leicht = {567, 571, 543}, schwer = {583, 536, 573}, boss = {600},
        namen = {'Graupelz', 'Urs', 'Reißzahn', 'Donnertatze'}, beinamen = {der.hungrig, der.zorn, der.narbe, {'der Alte vom Berg', 'the Old One'}}},
    {id = 'raeuber', farbe = 0xB89A5C, bild = 1306, leicht = {273, 260, 307, 308}, schwer = {313, 304, 298, 280}, boss = {315},
        namen = {'Hakon', 'Rogar', 'Bertram', 'Wulf'}, beinamen = {der.eisern, der.narbe, {'der Halsabschneider', 'the Cutthroat'}, der.grausam}},
    {id = 'drachen', ab = 3, farbe = 0xE07A30, bild = 1275, leicht = {35, 57, 58, 96}, schwer = {59, 97, 98, 54}, boss = {52},
        namen = {'Vyrathax', 'Sathregor', 'Ignarion', 'Kaltschuppe'}, beinamen = {der.uralt, {'Feueratem', 'Firebreath'}, {'der Himmelsschatten', 'Skyshadow'}, der.zorn}},
    {id = 'mumien', ab = 2, langsam = true, farbe = 0xE0C070, bild = 1283, leicht = {65, 66, 69}, schwer = {44, 64}, boss = {64, 44},
        namen = {'Amun-Rakh', 'Sethis', 'Khefra', 'Nekhtar'}, beinamen = {der.uralt, {'der Sandkönig', 'the Sand King'}, der.still, der.grausam}},
    {id = 'riesen', ab = 5, farbe = 0xA89888, bild = 1274, leicht = {41, 42}, schwer = {43, 49, 73, 124}, boss = {137, 51},
        namen = {'Hrungar', 'Bolgrimm', 'Ymmar', 'Steinfaust'}, beinamen = {der.knochen, {'der Bergspalter', 'Mountainsplitter'}, der.hungrig, der.uralt}},
    {id = 'daemonen', ab = 5, farbe = 0xFF5030, bild = 1783, leicht = {45, 60, 61, 68}, schwer = {187, 205, 94, 62}, boss = {185, 250, 53},
        namen = {'Azgaroth', 'Belzhar', 'Morgorath', 'Xul\'Karan'}, beinamen = {der.grausam, {'der Seelenfresser', 'Souleater'}, der.uralt, {'aus der Tiefe', 'of the Deep'}}},
    {id = 'harpyien', ab = 4, farbe = 0x9A6AC8, bild = 1439, leicht = {47, 107, 93}, schwer = {70, 106, 92}, boss = {95},
        namen = {'Skreela', 'Kreischa', 'Windklaue', 'Mirgana'}, beinamen = {{'die Schwarze', 'the Black'}, {'die Kreischende', 'the Screamer'}, {'Königin der Lüfte', 'Queen of the Skies'}}},
    {id = 'piraten', ab = 3, farbe = 0x5CA0C0, bild = 1763, leicht = {171, 173, 174, 178}, schwer = {175, 179, 180, 215, 170}, boss = {214, 215},
        namen = {'Käpt\'n Grindbart', 'Käpt\'n Salzbein', 'Haken-Jorin', 'Schwarzer Tobb'}, beinamen = {der.schlaechter, {'Schrecken der Küste', 'Terror of the Coast'}, der.narbe}},
    {id = 'kult', ab = 7, farbe = 0xD03050, bild = 1282, leicht = {258, 264, 312}, schwer = {262, 270, 266}, boss = {271, 264},
        namen = {'Meister Valkor', 'Meister Drezen', 'Ismael', 'Orvath'}, beinamen = {{'der Blutrufer', 'the Bloodcaller'}, der.still, {'der Verhüllte', 'the Veiled'}}},
    {id = 'elfen', ab = 6, farbe = 0x7A60E0, bild = 1260, leicht = {105, 319}, schwer = {133, 140}, boss = {319, 133},
        namen = {'Zhar\'Ithil', 'Nyx\'Aril', 'Vel\'Tharis'}, beinamen = {{'die Dunkelklinge', 'Darkblade'}, der.still, der.grausam}},
    {id = 'hoelle', ab = 8, farbe = 0xE040A0, bild = 1826, leicht = {202, 200, 209, 211}, schwer = {210, 344, 203, 346}, boss = {350, 345},
        namen = {'Gorrmaul', 'Schlundar', 'Khazmodar', 'Ruxx'}, beinamen = {{'aus der Unterwelt', 'of the Underworld'}, der.hungrig, der.knochen}},
    {id = 'zwerge', ab = 6, farbe = 0x90A0B0, bild = 1858, leicht = {355, 709, 710}, schwer = {711, 713}, boss = {711},
        namen = {'Durgan', 'Borrik', 'Thrain'}, beinamen = {{'der Verfluchte', 'the Cursed'}, der.eisern, {'Tiefhammer', 'Deephammer'}}},
}

T.namen_en = {['Käpt\'n Grindbart'] = 'Captain Grimbeard', ['Käpt\'n Salzbein'] = 'Captain Saltleg', ['Haken-Jorin'] = 'Hook Jorin', ['Schwarzer Tobb'] = 'Black Tobb', ['Meister Valkor'] = 'Master Valkor',
    ['Meister Drezen'] = 'Master Drezen', ['Raffzahn'] = 'Snagtooth', ['Graupelz'] = 'Greypelt', ['Reißzahn'] = 'Fang', ['Donnertatze'] = 'Thunderpaw', ['Kaltschuppe'] = 'Coldscale', ['Steinfaust'] = 'Stonefist',
    ['Kreischa'] = 'Shrieka', ['Windklaue'] = 'Windclaw'}
T.schatz = {76, 118}
for _, t in ipairs(T.themen) do T[t.id] = t end
return T
