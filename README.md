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
