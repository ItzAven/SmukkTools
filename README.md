# Smukk Tools

Kétnyelvű, statikus Windows-eszköztár GitHub Releases letöltésekkel. A weboldalhoz nincs szükség fordításra vagy csomagtelepítésre.

## Kipróbálás

1. Csomagold ki a teljes ZIP-et, és nyisd meg az `index.html` fájlt. Hagyd mellette az `assets` mappát.
2. Ha a böngésző tiltja a helyi fájlokat, a kicsomagolt mappában indíts helyi webszervert. Például telepített Python 3-mal a `python -m http.server 8000 --bind 127.0.0.1` paranccsal, majd nyisd meg a [helyi oldalt](http://127.0.0.1:8000/).
3. A nyelvet a földgömbnél válthatod. Első indításkor magyar nyelvű böngészőben magyarul, egyébként angolul nyílik meg. A könyvjelzők, a nyelv, a nézet és a mozgás beállításai csak a böngésződben maradnak.

A keresőbe a `/` billentyűvel is beléphetsz. A keresés az ékezetek nélküli szavakat is felismeri. A részleteket az Escape gombbal bezárhatod. Próbáld ki az öt billentyűt az illusztráción. A mozgást a szünet gombbal állíthatod meg. A weboldal tiszteletben tartja a rendszer csökkentett mozgás beállítását.

## Frissítés GitHub Pages-en

- Mentsd el az aktuális verziót, vagy dolgozz új Git-ágon. Ha a feltöltés óta módosult a programlista, egyeztesd a frissebb bejegyzéseket a csomagban lévő `programs.json` fájllal.
- Másold a mappa **tartalmát** a meglévő webhely gyökerébe, az `assets` mappával és a `shared.js` fájllal együtt. Az `index.html` maradjon a korábbi helyén.
- Az adminfelület a tároló alapértelmezett ágának gyökerében lévő `programs.json` fájlt szerkeszti. A GitHub Pages közzétételi beállításainál ellenőrizd, hogy a webhely ezt a fájlt használja.
- A letölthető programok a GitHub Releases felületén maradnak. A ZIP csak a weboldalt tartalmazza.

## Programok kezelése

A lábléc **Admin** linkje az `admin.html` fájlra mutat. Saját, megbízható HTTPS-oldaladról csatlakozz. A GitHubon csak a kívánt tárolóra hozz létre fine-grained tokent, a Contents résznél Read and write jogosultsággal. Ne küldd el a tokent üzenetben, és ne tedd a forráskódba. A jogosultságot a GitHub ellenőrzi. Az adminoldal a tokent csak a memóriában tartja.

Válassz ki egy fájlt a kiadások közül, vagy illeszd be a fájl közvetlen GitHub Releases címét. Ellenőrizd a verziót és az ellenőrzőösszeget. Az alapleíráshoz és az útmutatóhoz külön magyar szöveget is megadhatsz. A letöltési cím kézi módosítása törli a régi ellenőrzőösszeget. Mentés után az admin visszaolvassa és ellenőrzi a változást. Az eltávolítás a katalógusból veszi ki a bejegyzést, a kiadott fájl érintetlen marad.

Webszerveren mindig a `programs.json` a forrás. A fájlkezelőből megnyitott helyi bemutató az `assets/offline.js` másolatát olvassa. A GitHubon végzett szerkesztések ezt a külön másolatot nem frissítik. Új helyi másolatot a friss `programs.json` mellől a következő paranccsal készíthetsz, ha telepítve van a Node.js.

```sh
node -e "const fs=require('node:fs'); fs.writeFileSync('assets/offline.js','window.smukkOffline = '+JSON.stringify(JSON.parse(fs.readFileSync('programs.json','utf8')),null,2))"
```

## Megjelenés és licencek

A közös színeket a `style.css` elején szerkesztheted. A billentyűzet saját Blender-modellből készült, a böngésző tömörített WebP-képeket jelenít meg. A DM Sans és a Space Grotesk betűtípusok SIL Open Font License alatt érhetők el. A licencek az `assets` mappában vannak. A Brave és GitHub jelek forrása a [Simple Icons](https://simpleicons.org/) v14. A márkák jogai a tulajdonosaikat illetik.
