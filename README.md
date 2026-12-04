# AIS-as
Projekto tikslas – palengvinti dėstytojų darbą administruojant studijų modulius, studentus bei jų
pažymius ir suteikti studentams galimybę patogiai stebėti savo mokymosi rezultatus.

Veikimo principas – kuriamą platformą sudaro internetinė aplikacija, kuria naudosis studentai ir
dėstytojai. Dėstytojas sistemoje galės kurti ir valdyti savo dėstomus modulius, priskirti studentus bei
įrašyti jų pažymius. Studentas galės peržiūrėti jam priskirtus modulius ir juose gautus pažymius.

Pagrindinė sistemos objektų hierarchija yra “modulis → studentas → pažymys”. Vienas modulis
gali būti susietas su keliais studentais, o vienas studentas konkrečiame modulyje gali turėti kelis
pažymius

Funkciniai reikalavimai:
  Neprisijungęs sistemos naudotojas galės:
    1. Užsiregistruoti sistemoje;
    2. Prisijungti prie svetainės.
  Dėstytojas galės:
    1. Atsijungti nuo svetainės.
    2. Sukurti modulį.
    3. Redaguoti modulio informaciją.
    4. Pašalinti modulį.
    5. Pridėti studentus prie modulio.
    6. Pašalinti studentus iš modulio.
    7. Įrašyti studento pažymį.
    8. Redaguoti studento pažymį.
    9. Pašalinti studento pažymį.
    10. Peržiūrėti modulio studentų ir jų pažymių sąrašą.
  Studentas galės:
    1. Atsijungti nuo svetainės.
    2. Peržiūrėti sau priskirtus modulius.
    3. Peržiūrėti modulio informaciją.
    4. Peržiūrėti savo pažymius pasirinktame modulyje.
    5. Peržiūrėti konkretaus pažymio informaciją.
    6. Peržiūrėti savo pažymių suvestinę.
    7. Peržiūrėti savo paskyros informaciją.

## Paleidimas ir demonstraciniai duomenys

Reikalingi Docker ir .NET 10 SDK. Iš projekto šakninio katalogo paleiskite
duomenų bazę, pritaikykite migraciją ir įrašykite demonstracinius duomenis:

```powershell
docker compose up -d --wait db
dotnet ef database update --project AISas.Api
docker compose --profile seed run --rm seed
dotnet run --project AISas.Api --launch-profile http
```

Jei `dotnet ef` neįdiegtas, įdiekite jį komanda
`dotnet tool install --global dotnet-ef --version 9.0.21`.
Prieš paleidžiant `seed`, migracija turi būti pritaikyta; jei lentelių nėra,
komanda baigsis klaida. `seed` paleidžiamas tik nurodžius `seed` profilį.

Tuščioje bazėje sukuriami 6 moduliai, 10 studentų, 18 registracijų ir 22
pažymiai. Pakartotinis paleidimas nedubliuoja identiškų įrašų ir nekeičia
esamų modulių ar studentų. Moduliai atpažįstami pagal kodą, studentai pagal
el. pašto adresą, o pažymiai pagal registraciją, reikšmę, datą ir komentarą.
Jei esamo modulio kodas ar studento el. paštas sutampa su demonstraciniais,
bus naudojamas esamas įrašas. Pakeisti demonstraciniai pažymiai gali būti
įrašyti iš naujo kaip atskiri pažymiai.

## API puslapiavimas

Visi sąrašų galiniai taškai priima `page` (nuo 1) ir `pageSize` (nuo 1 iki 100)
užklausos parametrus. Numatytoji reikšmė yra `page=1&pageSize=20`. Atsakyme
pateikiami `items`, dabartinis puslapis, puslapio dydis, bendras įrašų skaičius
(`totalCount`) ir puslapių skaičius (`totalPages`).

Pavyzdžiai:

```text
GET /api/modules?page=1&pageSize=10
GET /api/modules/1/students?page=2&pageSize=10
GET /api/modules/1/students/1/grades?page=1&pageSize=5
```

## API filtravimas

- Moduliai: `name`, `code` (teksto dalis), `credits` (tikslus skaičius 1–60).
- Modulio studentai: `firstName`, `lastName`, `email` (teksto dalis).
- Studentų pažymiai: `value` (tikslus skaičius 1–10), `dateFrom` ir `dateTo`
  (imtinai, formatas `YYYY-MM-DD`, pagal saugomą pažymio datą).

Teksto palyginimo didžiųjų ir mažųjų raidžių jautrumas priklauso nuo MySQL
stulpelių palyginimo taisyklių (collation). Tuščias teksto filtras netaikomas.
Neteisingi filtrai arba atvirkštinis datų intervalas grąžina HTTP 400.

```text
GET /api/modules?name=programming&credits=6&pageSize=5
GET /api/modules/1/students?lastName=Kazlauskas
GET /api/modules/1/students/1/grades?value=9&dateFrom=2026-11-01&dateTo=2026-11-30
```
