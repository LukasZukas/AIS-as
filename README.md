# AIS-as
Projekto tikslas – palengvinti dėstytojų darbą administruojant studijų modulius, studentus bei jų
pažymius ir suteikti tėvams galimybę patogiai stebėti savo vaikų mokymosi rezultatus.

Veikimo principas – kuriamą platformą sudaro internetinė aplikacija, kuria naudosis dėstytojai, tėvai
ir administratorius. Dėstytojas sistemoje galės kurti ir valdyti savo dėstomus modulius, priskirti
studentus bei įrašyti jų pažymius. Tėvas galės peržiūrėti savo vaikams priskirtus modulius ir juose
gautus pažymius. Administratorius valdys naudotojų roles ir susies tėvus su jų vaikais.

Studentai yra taikomosios srities objektai, o ne sistemos naudotojai: jie neturi paskyrų, jų
duomenis tvarko dėstytojai, o peržiūri tėvai.

Pagrindinė sistemos objektų hierarchija yra “modulis → studentas → pažymys”. Vienas modulis
gali būti susietas su keliais studentais, o vienas studentas konkrečiame modulyje gali turėti kelis
pažymius.

Funkciniai reikalavimai:
  Neprisijungęs sistemos naudotojas galės:
    1. Užsiregistruoti sistemoje (kaip tėvas).
    2. Prisijungti prie svetainės (jei įjungta, su dviejų faktorių autentifikacijos kodu).
  Kiekvienas prisijungęs naudotojas (dėstytojas, tėvas, administratorius) galės:
    1. Atsijungti nuo svetainės.
    2. Atsijungti visuose įrenginiuose.
    3. Peržiūrėti savo paskyros informaciją.
    4. Įjungti ir išjungti dviejų faktorių autentifikaciją (Google Authenticator).
  Dėstytojas galės:
    1. Sukurti modulį.
    2. Redaguoti savo modulio informaciją.
    3. Pašalinti savo modulį.
    4. Pridėti studentus prie savo modulio.
    5. Redaguoti studento informaciją.
    6. Pašalinti studentus iš savo modulio.
    7. Įrašyti studento pažymį.
    8. Redaguoti studento pažymį.
    9. Pašalinti studento pažymį.
    10. Peržiūrėti modulio studentų ir jų pažymių sąrašą.
  Tėvas galės:
    1. Peržiūrėti savo vaikų sąrašą.
    2. Peržiūrėti vaikui priskirtus modulius.
    3. Peržiūrėti modulio informaciją.
    4. Peržiūrėti vaiko pažymius pasirinktame modulyje.
    5. Peržiūrėti konkretaus pažymio informaciją.
    6. Peržiūrėti vaiko pažymių suvestinę.
  Administratorius galės:
    1. Peržiūrėti naudotojų sąrašą ir filtruoti jį pagal rolę.
    2. Pakeisti naudotojo rolę (pvz., paskirti dėstytoju).
    3. Susieti tėvą su vaiku (studentu).
    4. Panaikinti tėvo ir vaiko susiejimą.
    5. Išjungti naudotojo dviejų faktorių autentifikaciją (pvz., praradus telefoną).
    6. Kurti, redaguoti ir šalinti bet kurį modulį bei priskirti jam dėstytoją.
    7. Tvarkyti bet kurio modulio studentus ir pažymius.
    8. Peržiūrėti bet kurio studento pažymių suvestinę.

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

## API atsakymų kodai

Sėkmingų atsakymų HTTP būsenos kodai:

| Kodas | Reikšmė | Kada grąžinamas |
|---|---|---|
| `200 OK` | Užklausa įvykdyta | Grąžinant įrašą, įrašų sąrašą arba sėkmingai atnaujinus įrašą. |
| `201 Created` | Įrašas sukurtas | Sukūrus modulį, studento priskyrimą moduliui arba pažymį. |
| `204 No Content` | Užklausa įvykdyta be turinio | Sėkmingai ištrynus modulį, studento priskyrimą moduliui arba pažymį. |

Klaidų atsakymuose naudojami šie HTTP būsenos kodai:

| Kodas | Reikšmė | Kada grąžinamas |
|---|---|---|
| `400 Bad Request` | Neteisinga užklausa | Trūksta privalomų arba neteisingai nurodyti užklausos duomenys; puslapiavimo ar filtravimo parametrai netinkami; `dateFrom` yra vėlesnė už `dateTo`; apskaičiuojamas puslapio poslinkis viršija leistiną reikšmę. |
| `404 Not Found` | Įrašas nerastas | Nurodytas modulis neegzistuoja, studentas nėra priskirtas nurodytam moduliui arba pažymys nerastas tame studento ir modulio kontekste. |
| `409 Conflict` | Duomenų konfliktas | Jau naudojamas modulio kodas arba el. pašto adresas, arba studentas jau priskirtas moduliui. |
| `422 Unprocessable Entity` | Neleistina reikšmė | Pažymio reikšmė nepatenka į intervalą nuo 1 iki 10. |

Klaidų atsakymai pateikiami `ProblemDetails` formatu su `title`, `detail` ir
`status` laukais. Automatinės užklausos duomenų validavimo klaidos grąžina
`400` atsakymą su `ValidationProblemDetails` formatu.

## Autentifikacija ir autorizacija (2 laboratorinis darbas)

Naudojama vietinė autentifikacija su JWT. Visi prieigos taškai, išskyrus registraciją,
prisijungimą ir žetonų atnaujinimą, reikalauja antraštės `Authorization: Bearer <access token>`.

### Rolės

| Rolė | Kas tai | Kaip gaunama |
|---|---|---|
| `Admin` | Sistemos administratorius: valdo roles ir tėvų–vaikų ryšius, gali viską | Demo paskyra |
| `Lecturer` | Dėstytojas: kuria modulius ir valdo **savo** modulių studentus ir pažymius | Administratorius pakeičia rolę |
| `Parent` | Tėvas: peržiūri **savo vaikų** modulius ir pažymius | Kiekviena nauja registracija |

Tėvas su vaiku (studentu) susiejamas lentelėje `StudentParents` (daug-su-daug: tėvas gali
turėti kelis vaikus, vaikas – du tėvus). Susieti gali tik administratorius, kad tėvas negalėtų
pats „prisiskirti“ svetimo vaiko.

### Panaudojimo atvejai ir prieigos taškai

| Atvejis | Metodas ir kelias |
|---|---|
| Registracija / prisijungimas | `POST /api/auth/register`, `POST /api/auth/login` |
| Atsijungimas | `POST /api/auth/logout` |
| Modulio kūrimas, redagavimas, šalinimas | `POST /api/modules`, `PUT`/`DELETE /api/modules/{moduleId}` |
| Studento pridėjimas / pašalinimas iš modulio | `POST /api/modules/{moduleId}/students`, `DELETE .../students/{studentId}` |
| Pažymio įrašymas, redagavimas, šalinimas | `POST .../students/{studentId}/grades`, `PUT`/`DELETE .../grades/{gradeId}` |
| Modulio studentai ir jų pažymiai | `GET /api/modules/{moduleId}/gradebook` |
| Vaikui priskirti moduliai | `GET /api/modules` (tik vaikų moduliai), `GET /api/modules?studentId={id}` |
| Modulio informacija | `GET /api/modules/{moduleId}` |
| Vaiko pažymiai modulyje | `GET /api/modules/{moduleId}/students/{studentId}/grades` |
| Konkretus pažymys | `GET .../grades/{gradeId}` |
| Pažymių suvestinė | `GET /api/students/{studentId}/summary` |
| Paskyros informacija (su vaikų sąrašu) | `GET /api/auth/me` |
| Žetonų atnaujinimas | `POST /api/auth/refresh` |
| Admin: naudotojai, rolės, vaikų susiejimas | `GET /api/users`, `PUT /api/users/{id}/role`, `GET`/`POST /api/users/{id}/children`, `DELETE /api/users/{id}/children/{studentId}` |

`gradebook` ir `summary` yra suvestiniai resursai, sudaryti iš kelių esybių
(Module, User, Enrollment, Student, Grade).

### Teisės

| Resursas | Skaitymas | Kūrimas / keitimas / trynimas |
|---|---|---|
| Moduliai | `Admin`, `Lecturer` – visi; `Parent` – tik vaikų moduliai | `Lecturer` kuria (tampa modulio dėstytoju), keičia ir trina **tik savo**; `Admin` – visus |
| Modulio studentai | `Admin`, modulio dėstytojas; `Parent` – tik savo vaikai | `Admin`, **to modulio** dėstytojas |
| Pažymiai | `Admin`, modulio dėstytojas, **vaiko tėvas** | `Admin`, **to modulio** dėstytojas |
| Modulio žurnalas (`gradebook`) | `Admin`, **to modulio** dėstytojas | – |
| Pažymių suvestinė (`summary`) | `Admin`, **vaiko tėvas** | – |

Rolės tikrinamos `[Authorize(Roles = ...)]` atributais, o ryšys su konkrečiu resursu
(ar dėstytojas dėsto šį modulį, ar tėvas yra šio studento tėvas) – `Auth/AccessService.cs`.
Hypermedia nuorodos `update`/`delete`/`gradebook` rodomos tik tada, kai naudotojas gali tą veiksmą atlikti.

### Žetonai

- Žetoną kuria `Auth/TokenService.cs`. Jame saugomi `sub` (naudotojo ID), `email`, `role`,
  `sid` (sesijos ID) ir `jti`. Pasirašoma HMAC-SHA256 (`HS256`) raktu `Jwt:SigningKey`
  (vystymui – `appsettings.Development.json`, produkcijoje – aplinkos kintamasis `Jwt__SigningKey`).
- `accessToken` galioja 15 min., `refreshToken` – 7 d. Refresh žetonai DB saugomi tik kaip
  SHA-256 maiša; kiekvienas atnaujinimas išduoda naują porą (rotacija), o pakartotinai
  panaudotas senas žetonas atšaukia visą sesiją.
- Atsijungimas atšaukia sesiją: neveikia nei jos `refreshToken`, nei `accessToken`
  (kiekvienos užklausos metu tikrinama, ar `sid` sesija aktyvi).
- Slaptažodžiai saugomi `PasswordHasher` (PBKDF2 su druska) maišomis.

| Kodas | Kada grąžinamas |
|---|---|
| `401 Unauthorized` | Nėra žetono, jis pasibaigęs, suklastotas, sesija atsijungusi; neteisingas slaptažodis arba refresh žetonas. |
| `403 Forbidden` | Žetonas galioja, bet rolė ar ryšys su resursu neleidžia veiksmo (pvz., tėvas žiūri svetimo vaiko pažymius, kitas dėstytojas keičia pažymį). |

### Dviejų faktorių autentifikacija (2FA, Google Authenticator)

Naudojami TOTP kodai (RFC 6238): 6 skaitmenys, keičiasi kas 30 s. Kodą skaičiuoja ir serveris,
ir programėlė iš bendro slapto rakto. Įgyvendinta `Auth/TwoFactorService.cs` (Otp.NET, QRCoder).

| Metodas | Kelias | Aprašas |
|---|---|---|
| `POST` | `/api/auth/2fa/setup` | Sugeneruoja slaptą raktą; grąžina `secret`, `otpAuthUri` ir `qrCodeDataUri` (PNG QR kodas, kurį nuskaito Google Authenticator). 2FA dar neįjungta. |
| `POST` | `/api/auth/2fa/enable` | `{ "code": "123456" }` – pirmasis kodas iš programėlės įjungia 2FA. |
| `POST` | `/api/auth/2fa/disable` | `{ "code": "123456" }` – išjungia 2FA (reikia galiojančio kodo, ne tik žetono). |
| `POST` | `/api/auth/login` | Jei 2FA įjungta, grąžina **`202`** su `twoFactorToken` (galioja 5 min.) vietoj žetonų. |
| `POST` | `/api/auth/login/2fa` | `{ "twoFactorToken": "...", "code": "123456" }` – grąžina `accessToken` ir `refreshToken`. |
| `DELETE` | `/api/users/{id}/two-factor` | Administratorius išjungia 2FA naudotojui, praradusiam telefoną (atšaukia jo sesijas). |

Apsaugos:
- Slaptas raktas DB saugomas užšifruotas AES-GCM raktu `TwoFactor:EncryptionKey`
  (vystymui – `appsettings.Development.json`, produkcijoje – `TwoFactor__EncryptionKey`).
- `twoFactorToken` turi kitą `audience` (`AISas.Client:2fa`), todėl jo negalima naudoti kaip access žetono.
- Tas pats kodas antrą kartą nepriimamas (saugomas paskutinio panaudoto laiko žingsnio numeris).
- Po 5 neteisingų kodų 2FA užrakinama 5 min. (`429 Too Many Requests`).
- `login`, `login/2fa`, `register` ir `refresh` ribojami iki 20 užklausų per minutę iš vieno IP
  (`RateLimiting:AuthPermitsPerMinute`), viršijus – `429`. Tai saugo ir nuo slaptažodžių spėliojimo.

Postman kolekcija `AISas API - Two-factor (2FA)` kodus apskaičiuoja pre-request skriptuose,
todėl ją galima paleisti be telefono. Norint išbandyti su telefonu, `qrCodeDataUri` reikia atidaryti
naršyklėje ir nuskaityti.

### Demonstraciniai naudotojai

Paleidus API `Development` aplinkoje sukuriami trūkstami demo naudotojai
(`Auth/DevUserSeeder.cs`), visų slaptažodis `Password123!`:

- `admin@example.test` – `Admin`
- `Lecturer`: `lecturer.petraitis@example.test` (CS101, CS102, CS201),
  `lecturer.jonaitiene@example.test` (DB201, DB202, AI201), `lecturer.kairys@example.test`
  (WEB301, WEB302, SEC301), `lecturer.vaitkus@example.test` (CS301, NET201),
  `lecturer.mazeika@example.test` (MAT101)
- `Parent`: `andrius.kazlauskas@example.test` (Jonas ir Emilija), `rasa.petrauskiene@example.test` (Ieva),
  `vida.jankauskiene@example.test` (Mantas), `laima.vaitkiene@example.test` (Greta),
  `dalia.balciuniene@example.test` (Tomas)

Paleidimo tvarka: `docker compose up -d` → `dotnet ef database update --project AISas.Api`
→ `docker compose --profile seed run --rm seed` → `dotnet run --project AISas.Api`.

Postman kolekcija `AISas API - Auth and roles` eina per visus panaudojimo atvejus ir
patikrina 401/403 atvejus, žetonų rotaciją ir atsijungimą.

## Naudotojo sąsaja (3 laboratorinis darbas)

Kodas yra kataloge `frontend/`.

### Technologijos

- **React 19 + TypeScript**, surinkimas su **Vite**. Alternatyvos: Angular (daugiau šabloninio kodo, sunkesnis mažam projektui), Vue (panašus, bet komanda geriau pažįsta React), grynas JS (būtų reikėję patiems rašyti maršrutizavimą ir būsenos valdymą).
- **react-router-dom** – maršrutai (`/modules`, `/modules/:id`, `/modules/:id/students/:studentId`, `/children`, `/children/:id`, `/profile`, `/admin/users`).
- **lucide-react** – vektorinės (SVG) ikonos meniu punktuose ir mygtukuose.
- **@fontsource-variable/manrope** – nestandartinis šriftas, įtrauktas kaip npm paketas (failai patenka į surinkimą, nereikia išorinio CDN).
- Būsena laikoma React kontekstuose: `AuthContext` (prisijungęs naudotojas, prisijungimas su 2FA, atsijungimas) ir `ToastProvider` (pranešimai naudotojui vietoje `alert()`).

### Architektūra

| Katalogas | Paskirtis |
|---|---|
| `src/api/client.ts` | `fetch` apvalkalas: prideda `Authorization`, gavęs 401 vieną kartą atnaujina žetoną (`/api/auth/refresh`) ir pakartoja užklausą; atnaujinimas vykdomas per Web Locks, todėl kelios naršyklės kortelės nenaudoja to paties atnaujinimo žetono du kartus |
| `src/api/endpoints.ts` | visi API kvietimai (auth, modules, students, grades, users) |
| `src/auth/` | `AuthContext`, `RequireAuth` (maršrutų apsauga pagal rolę) |
| `src/components/` | maketas (antraštė, meniu, poraštė), modaliniai langai, formų laukai, pranešimai, įkėlimo animacijos |
| `src/pages/` | puslapiai |
| `src/styles/global.css` | spalvų paletė (CSS kintamieji), animacijos, adaptyvumas |

Veiksmų mygtukai (redaguoti, šalinti, pridėti įvertinimą) rodomi tik tada, kai API atsakyme yra atitinkama hipermedijos nuoroda (`links`), todėl teisės sąsajoje sutampa su serverio teisėmis.

Žetonai saugomi `localStorage` (raktas `aisas.session`). Tai paprasčiausias variantas statinei svetainei kitame domene; trūkumas – XSS atveju žetonas pasiekiamas skriptams, todėl prieigos žetonas galioja tik 15 min., o atnaujinimo žetonai rotuojami ir pakartotinis panaudojimas atšaukia visą sesiją.

### Reikalavimų vieta kode

- **CRUD per sąsają**: moduliai (`ModuleFormModal`), studentai (`StudentFormModal`), įvertinimai (`GradeFormModal`); kūrimas, redagavimas ir šalinimas vyksta modaliniuose languose, šalinimas patvirtinamas `ConfirmDialog`.
- **Įvesties elementai**: teksto, el. pašto, slaptažodžio, skaičiaus, datos laukai, `textarea`, `select`, radijo mygtukai (įvertinimo reikšmė, rolių filtras), žymimasis langelis (registracija).
- **Registracija, prisijungimas, 2FA, žetono atnaujinimas**: `pages/AuthPages.tsx`, `api/client.ts`.
- **Adaptyvūs paveikslėliai**: `img` su `srcset` (dvi raiškos) ir `sizes` prisijungimo ir tuščių sąrašų vaizduose (`assets/hero*.png`, `assets/empty-state*.png`).
- **Animacijos**: įkėlimo suktukas ir „skeleton“ kortelės (`Feedback.tsx`), mygtukų ir kortelių `:hover`, modalinių langų ir pranešimų atsiradimas, įvertinimų vidurkio juostos. Įjungus `prefers-reduced-motion` animacijos išjungiamos.
- **Adaptyvumas**: lūžio taškai `1024px` ir `768px` (`global.css` pabaigoje). Iki 768px meniu paslepiamas po „hamburger“ mygtuku, lentelės rodomos kortelėmis.

### Paleidimas lokaliai

```bash
cd frontend
npm install
npm run dev        # http://localhost:5173, API tikimasi http://localhost:5201
```

Kitas API adresas nurodomas `VITE_API_URL` (pvz. faile `frontend/.env.local`). Demonstracinės paskyros prisijungimo puslapyje rodomos kūrimo režime arba kai `VITE_SHOW_DEMO_ACCOUNTS=true`.

### Talpinimas (Render)

Faile `render.yaml` aprašytos dvi paslaugos:

1. **aisas-api** – Docker paslauga iš `AISas.Api/Dockerfile`. Paleidžiant automatiškai pritaikomos migracijos, o tuščia DB užpildoma `seed.sql` ir demonstraciniais naudotojais. Sveikatos patikra `/health`.
2. **aisas-web** – statinė svetainė (`npm ci && npm run build`, katalogas `dist`, visi maršrutai perrašomi į `index.html`).

Render nesiūlo MySQL, todėl DB sukuriama kitur (pvz. Aiven nemokamas planas). Kintamieji:

| Kintamasis | Paslauga | Reikšmė |
|---|---|---|
| `ConnectionStrings__Default` | API | `Server=...;Port=...;Database=...;User=...;Password=...;SslMode=Required` |
| `Jwt__SigningKey` | API | sugeneruojamas automatiškai |
| `TwoFactor__EncryptionKey` | API | `openssl rand -base64 32` |
| `Cors__AllowedOrigins__0` | API | svetainės adresas, pvz. `https://aisas-web.onrender.com` |
| `VITE_API_URL` | svetainė | API adresas, pvz. `https://aisas-api.onrender.com` |

Pakeitus `VITE_API_URL`, svetainę reikia surinkti iš naujo (reikšmė įrašoma surinkimo metu).

## Dokumentacija

- **API specifikacija:** [api-spec.yaml](api-spec.yaml) (OpenAPI 3.1). Kiekvienam metodui aprašyti galimi atsako kodai ir
  pateikti panaudojimo pavyzdžiai (užklausa ir atsakymas), gauti iš tikrų užklausų į API. Patogiausia peržiūrėti
  https://editor.swagger.io (File → Import file).
- **Interaktyvi API dokumentacija:** API puslapis `/docs` (Scalar), pvz.
  https://aisas-api-lukzuk1.azurewebsites.net/docs arba lokaliai http://localhost:5201/docs. Ji generuojama iš
  kodo: aprašymai iš `///` komentarų valdikliuose ir DTO, užklausų ir atsakymų pavyzdžiai (sėkmės ir klaidų
  atvejais) iš [AISas.Api/OpenApi/examples.json](AISas.Api/OpenApi/examples.json), sudėti
  [OpenApiDocumentation.cs](AISas.Api/OpenApi/OpenApiDocumentation.cs). Mašininis formatas: `/openapi/v1.json`
  ir `/openapi/v1.yaml`. Puslapyje mygtuku „Test“ galima siųsti užklausas su prisijungimo žetonu.
- **Naudotojo sąsajos projektas:** [docs/ui/](docs/ui/) – prisijungimo, modulių sąrašo ir vaiko pažymių
  suvestinės wireframe'ai (PNG ir SVG).
