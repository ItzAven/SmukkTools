> LICENSE.TXT covers .NET components, not the application as a whole.

# Smukk Island 1.0 • béta 5

Windows 10 2004 (19041) vagy újabb, illetve Windows 11, x64. A csomag saját .NET 8 futtatókörnyezetet tartalmaz. Az EXE nincs digitálisan aláírva. A SmartScreen figyelmeztethet az ismeretlen kiadóra. Ellenőrizd a fájl eredetét és az SHA-256 értéket. Ne kapcsold ki a vírusvédelmet.

## Használat

1. Lépj ki a korábbi verzióból a tálcaikon jobb gombos menüjében. A Lite változathoz .NET 8 Desktop Runtime x64 kell. Az önálló verzió tartalmazza a futtatókörnyezetet.
2. Csomagold ki az EXE-t. A meglévő beállításokat automatikusan átveszi. Az első bemutató is a kapszulában nyílik.
3. Vidd az egeret a kapszulára. A fejléc bal kattintásra összecsukja a panelt, jobb kattintásra a beállításokat nyitja. Kikapcsolt rámutatásnál kattintással nyithatod meg.
4. A gyorsgombok balról jobbra az Átrendezés, a rögzítés, a megjelenés, a Plugin Store és a beállítások. A gombok felett az egérmutatóval megjelenik a nevük.
5. A Megjelenés lapot görgesd le a kapcsolókig. Az Auto szín a témát követi. A kézi szín felülírja, új témaválasztáskor visszaáll az Auto. A nyitott kapszula legalább 90%-ban fedett az olvashatóság miatt. A szerkesztő teljesen fedett.
6. A Kész vagy az Esc visszalép. A beállítások közben a panel nyitva marad. A fájlválasztó külön rendszerablakban jelenik meg.
7. Ha elrejted az Islandet, a tálcán a színes hanghullám ikonnal érheted el újra. Jobb kattintással kiléphetsz.

## Kipróbálás

- Indíts zenét egy Windows-médiavezérlést támogató alkalmazásban. A cím, a borító, a dal pozíciója és a vezérlők támogatása lejátszófüggő. A hullámok a teljes alapértelmezett hangkimenet jelszintjét követik. A Dynamic téma a borító közepéből vesz színmintát.
- A Vol gomb a Windows hangkimenetét, a Mikrofon gomb az alapértelmezett bemenetet némítja. A némítás kilépés után is megmaradhat. Az alkalmazás nem készít hangfelvételt.
- Az 1m és 5m visszaszámlálót indít. A Focus bekapcsolásával megjelenik a 25m gomb is. Egyszerre egy időzítő fut, az új felülírja a régit. A × leállítja. Kilépéskor megszűnik.
- A Beállításokban kiválaszthatsz egy megbízható EXE-t, írhatsz egy rövid jegyzetet és engedélyezheted a Windowszal való indítást. A jegyzet látható a nyitott kapszulán.
- A Gaming modul teljes képernyős ablaknál elrejti a kapszulát. Ha rosszkor tűnik el, kapcsold ki a tálcaikonon át elérhető Plugin Store-ban.
- Teszteld újraindítás után a mentett témát és kapcsolókat. Eltérő nagyítású monitorokon a pozíció külön ellenőrzést igényel.

## Adatok és eltávolítás

A beállítások és a jegyzet egyszerű szövegként kerülnek a %LOCALAPPDATA%\SmukkIsland\settings.json fájlba. Ne írj titkokat a jegyzetbe. Visszaállításhoz kilépés után nevezd át a fájlt. Hiba esetén itt lehet error.log is. Megosztás előtt töröld belőle a személyes útvonalakat.
Eltávolítás előtt kapcsold ki az automatikus indítást, lépj ki a tálcáról, majd töröld az EXE-t és szükség esetén a beállításmappát.

## Fordítás

.NET 8 SDK, NuGet hozzáférés. A projekt mappájában futtasd a következő parancsot.

    dotnet publish -c Release -o publish

A Windows-felület működése még nincs valódi Windows gépen ellenőrizve. A Plugin Store helyi kapcsolókat kínál. Időjárás, vágólapelőzmények, AVEN Connect, Island Fusion és frissítéskeresés ebben a bétában még nincs.

## Modulok átrendezése

A nyitott kapszula alsó sorának bal szélső gombja az Átrendezés. Fogj meg egy sort, húzd fel vagy le és a színes vonalnál engedd el. A panel szélén a lista görgethető. A Mentés rögzíti az új sorrendet. A Mégse vagy Esc visszavonja a módosítást. Az Alaphelyzet visszaállítja a gyári sorrendet, majd a Mentés gombbal fogadhatod el. A kikapcsolt elemek helye megmarad. Az óra a fejlécben marad, a Gaming háttérfunkció. Az időzítő és a fókusz egy soron osztozik.

## Lite build (.NET 8 Desktop Runtime x64)

    dotnet publish SmukkIsland.csproj -c Release -r win-x64 --self-contained false -p:EnableCompressionInSingleFile=false -o publish-lite
