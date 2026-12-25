# SmukkTools · Karbantartói útmutató

[SmukkTools](https://itzaven.github.io/SmukkTools/) · [Célkereszt-tervező](https://itzaven.github.io/SmukkTools/sight/) · [Letöltések ellenőrzése](https://itzaven.github.io/SmukkTools/#verify)

Kétnyelvű, statikus weboldal két Windows-programmal és öt böngészős eszközzel. A weboldalhoz nincs szükség fordításra vagy csomagtelepítésre.

## Kipróbálás

1. Csomagold ki a teljes ZIP-et, és nyisd meg az `index.html` fájlt. Tartsd meg a mappaszerkezetet, az `assets`, `downloads` és `sight` mappákkal együtt.
2. Ha a böngésző tiltja a helyi fájlokat, a kicsomagolt mappában indíts helyi webszervert. Például telepített Python 3-mal a `python -m http.server 8120 --bind 127.0.0.1` paranccsal, majd nyisd meg a [helyi oldalt](http://127.0.0.1:8120/).
3. A nyelvet a földgömbnél válthatod. Első indításkor magyar nyelvű böngészőben magyarul, egyébként angolul nyílik meg. A könyvjelzők, a nyelv, a színtéma, a nézet és a mozgás beállításai csak a böngésződben maradnak.

A keresőbe a `/` billentyűvel is beléphetsz. A keresés az ékezetek nélküli szavakat is felismeri. A részleteket az Escape gombbal bezárhatod. Próbáld ki az öt billentyűt az illusztráción. A mozgást a szünet gombbal állíthatod meg. A weboldal tiszteletben tartja a rendszer csökkentett mozgás beállítását.

## Angol bemutatók

Mind a hat beépített MP4 30 másodperces, 1280 × 720 képpontos, hang nélküli H.264-videó. Az angol útmutató a videón és az alatta lévő, időzített szövegben is látható. A kártyák Videó vagy Demo gombja megnyitja a lejátszót. A hat számozott gombbal öt másodpercenként léphetsz a bemutatóban.

| Eszköz | Fájl |
| --- | --- |
| Smukk Sight, Windows és böngésző | `assets/sight.mp4` |
| Brave Password Fix | `assets/brave.mp4` |
| Color picker | `assets/palette.mp4` |
| Keyboard test | `assets/keyboard.mp4` |
| Reaction test és Click test | `assets/mouse.mp4` |
| Image converter | `assets/image.mp4` |

A Smukk Sight felvétele az új kezelőfelületet mutatja szimulált Windows-kapcsolattal. A Brave videó a kötegfájl menüjét szemlélteti. A fájl rendszergazdai jogosultságot kér. A házirend módosításakor bezárja a Brave-et, ezért előbb mentsd a munkád.

A többi négy eszköz a böngészőben működik. A képek feldolgozása helyben történik, a billentyűteszt a párbeszédablak bezárásakor törli a listát. A Smukk Sight webes szerkesztőjéből JSON-fájlban viheted át a profilt a Windows-verzióba. A más ablakok felett is látható célkereszt a Windows-programban kapcsolható be.

## Frissítés GitHub Pages-en

- Mentsd el az aktuális verziót, vagy dolgozz új Git-ágon. Ha a feltöltés óta módosult a programlista, egyeztesd a frissebb bejegyzéseket a csomagban lévő `programs.json` fájllal.
- Másold a mappa **tartalmát** a meglévő webhely gyökerébe, az `assets` mappával és a `shared.js` fájllal együtt. Az `index.html` maradjon a korábbi helyén.
- Az adminfelület a tároló alapértelmezett ágának gyökerében lévő `programs.json` fájlt szerkeszti. A GitHub Pages közzétételi beállításainál ellenőrizd, hogy a webhely ezt a fájlt használja.
- A két letöltés a [GitHub-kiadások](https://github.com/ItzAven/SmukkTools/releases/tag/SMUKKTOOLS) között van. A tervező Windows-gombja is ide mutat. A letöltésszámlálót a GitHub nyilvános adataiból frissítjük, 15 perces gyorsítótárral.
- Új verziónál ellenőrizd a letöltött fájl SHA-256 értékét, és frissítsd a katalógust, a `SHA256SUMS.txt` listát, a kezdőlap statikus tartalmát és az `assets/offline.js` fájlt is. Ha változik a kiadás címe, frissítsd a `sight/index.html` letöltési linkjét is.
- Az aktuális katalógus alapján készülnek a böngészős ellenőrzőkártyák. A `verify.js` csak ismert SHA-256 értékhez társít forrásfájlt. Új kiadásnál rendeld hozzá a megfelelő forrást is. A kézi fájlellenőrzés biztonságos környezetben, HTTPS vagy localhost alatt, legfeljebb 128 MiB-os fájllal működik. A kiválasztott fájlt a böngésző olvassa be.
- A `source/Brave.fix.bat.txt` tartalma bájtról bájtra egyezik az ellenőrzött kiadással. A `.gitattributes` megőrzi az eredeti sorvégeket. A Smukk Sight referenciakódjához tartozó helyi EXE hashértéke eltér a GitHubon kiadottól. A forrásból való újrafordíthatóságot ehhez a kiadáshoz külön kell igazolni.
- A `sitemap.xml` a kezdőlapot és a `sight/` szerkesztőt sorolja fel. Új, önálló és indexelhető oldal esetén adj hozzá pontosan egy végleges URL-t. Az adminoldal `noindex` maradjon. A Google igazolófájlját őrizd meg eredeti nevén és tartalmával.

## Programok kezelése

A lábléc **Admin** linkje az `admin.html` fájlra mutat. A **Kipróbálás GitHub nélkül** gombbal megnyithatod a szerkesztőt. A demó változtatásai újratöltéskor vagy leválasztáskor eltűnnek.

Az éles mentés a GitHubon módosítja a katalógust. Saját, megbízható HTTPS-oldaladról csatlakozz. A GitHubon csak a kívánt tárolóra hozz létre fine-grained tokent, a Contents résznél Read and write jogosultsággal. Ne küldd el a tokent üzenetben, és ne tedd a forráskódba. A jogosultságot a GitHub ellenőrzi. Az adminoldal a tokent csak a memóriában tartja.

Válassz ki egy fájlt a kiadások közül, vagy illeszd be a fájl közvetlen GitHub Releases címét. Ellenőrizd a verziót és az ellenőrzőösszeget. Az alapleíráshoz és az útmutatóhoz külön magyar szöveget is megadhatsz. A letöltési cím kézi módosítása törli a régi ellenőrzőösszeget. Mentés után az admin visszaolvassa és ellenőrzi a változást. Az eltávolítás a katalógusból veszi ki a bejegyzést, a kiadott fájl érintetlen marad.

A Kiemelt jelölő az eszközt a lista elejére helyezi. Az Elrejtve opció elrejti a katalógusbejegyzést, viszont a fájl URL-je és az önálló böngészős eszközök továbbra is nyilvánosak. A verzió változtatásakor a korábbi adatok a verziótörténetbe kerülnek. A program saját linkjét a részleteknél másolhatod ki.

Ikonhoz és borítóhoz 10 MB alatti PNG, JPEG vagy WebP képet használj. Az admin tömöríti és a katalógusba ágyazza a képet. A katalógus felső mentési határa 950 000 bájt. A videó mező a fenti beépített útvonalakat vagy egy GitHub Release MP4 vagy WebM fájl közvetlen linkjét támogatja. Az egyedi videók a böngésző alaplejátszóját használják. A beépített filmek időzített szövegét a `demos.js` fájl tartalmazza.

Webszerveren mindig a `programs.json` a forrás. A fájlkezelőből megnyitott helyi bemutató az `assets/offline.js` másolatát olvassa. A GitHubon végzett szerkesztések ezt a külön másolatot nem frissítik. Új helyi másolatot a friss `programs.json` mellől a következő paranccsal készíthetsz, ha telepítve van a Node.js.

```sh
node -e "const fs=require('node:fs'); fs.writeFileSync('assets/offline.js','window.smukkOffline = '+JSON.stringify(JSON.parse(fs.readFileSync('programs.json','utf8')),null,2))"
```

## Megjelenés és licencek

A közös színeket a `style.css` elején szerkesztheted. A billentyűzet saját Blender-modellből készült, a böngésző tömörített WebP-képeket jelenít meg. A DM Sans és a Space Grotesk betűtípusok SIL Open Font License alatt érhetők el. A licencek az `assets` mappában vannak. A Brave és GitHub jelek forrása a [Simple Icons](https://simpleicons.org/) v14. A márkák jogai a tulajdonosaikat illetik.
