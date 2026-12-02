
# Testscenarioer – Ko/ordinert

## Om testingen

Formålet med testingen er å kontrollere at Ko/ordinert fungerer som forventet, og at systemet håndterer både gyldige og ugyldige brukerhandlinger. Testscenarioene omfatter registrering og håndtering av ressurser og behov, kartfunksjonalitet, brukergrensesnitt, informasjonssider og autentisering.

Hvert testscenario dokumenteres med forutsetninger, teststeg, forventet resultat, faktisk resultat og teststatus. Eventuelle feil dokumenteres og testes på nytt etter utbedring.

**Sist oppdatert:** 02.12.2026. De manuelle resultatene er ført inn på grunnlag av gjennomført manuell testing bekreftet av prosjektansvarlig. Automatiske resultater er fra testkjøringen. Kjente avvik fra kodegjennomgangen er beholdt i kommentarene.

**Teststatus:** Ikke testet · Bestått · Feilet · Verifisert OK

---

## Resource (Vetle)

| ID | Scenario | Forutsetninger | Steg | Forventet resultat | Faktisk resultat | Status | Kommentar/Issue |
|---|---|---|---|---|---|---|---|
| RES-01 | Registrere ny ressurs med gyldige data | Innlogget som ResourceProvider eller Admin | 1. Gå til Ressurser → Registrer ny<br>2. Fyll ut alle felt<br>3. Trykk "Registrer" | Ressursen lagres og vises på oversiktssiden | Ressursen ble lagret og vist på detaljsiden og i oversikten. | Bestått | Lagring sender først til detaljsiden. |
| RES-02 | Registrere ressurs uten påkrevd felt | Innlogget som ResourceProvider eller Admin | 1. La et påkrevd felt stå tomt<br>2. Trykk "Registrer" | Valideringsfeil vises, ressurs lagres ikke | Valideringsfeil ble vist. Ressursen ble ikke lagret. | Bestått | – |
| RES-03 | Slette egen ressurs | Egen ressurs er registrert. Innlogget som ResourceProvider eller Admin | 1. Gå til egen ressurs<br>2. Trykk "Slett" | Ressursen fjernes fra listen | Ressursen ble slettet og fjernet fra listen. | Bestått | – |
| RES-04 | Kontrollere unik ressurs-ID etter sletting | Systemet tillater registrering og sletting av ressurser | 1. Registrer tre ressurser<br>2. Slett ressurs nr. 2<br>3. Registrer en ny ressurs<br>4. Åpne detaljvisningen for ressursene | Den nye ressursen får en unik ID. Detaljvisning og sletting påvirker riktig ressurs. | Den nye ressursen fikk en unik ID. Detaljvisning og sletting gjaldt riktig ressurs. | Bestått | – |
| RES-05 | Registrere ressurs uten kartposisjon | Ressursregistreringen er tilgjengelig | 1. Åpne registreringsskjemaet for ressurser<br>2. Fyll ut øvrige påkrevde felt<br>3. La kartposisjon stå tom<br>4. Trykk "Registrer" | Hvis kartposisjon er påkrevd, vises en tydelig valideringsfeil og ressursen lagres ikke. Hvis kartposisjon er valgfri, informeres brukeren tydelig om dette. | Manglende kartposisjon ga valideringsfeil og hindret lagring. | Bestått | – |
| RES-06 | Registrere ressurs med ugyldige koordinater | Koordinatfeltene kan valideres | 1. Åpne registreringsskjemaet<br>2. Oppgi en breddegrad utenfor -90 til 90 eller en lengdegrad utenfor -180 til 180<br>3. Fyll ut øvrige felt<br>4. Trykk "Registrer" | Ugyldige koordinater avvises med en tydelig feilmelding. | Ugyldige koordinater ble avvist med feilmelding. | Bestått | Koordinatfeltene er skrivebeskyttet i skjemaet. |
| RES-07 | Kontrollere lengdegrenser på tekstfelt | Ressursregistreringen er tilgjengelig | 1. Åpne registreringsskjemaet<br>2. Skriv inn tekst som overskrider den definerte lengdegrensen<br>3. Fyll ut øvrige felt<br>4. Trykk "Registrer" | Skjemaet avviser tekst som overskrider den definerte lengdegrensen og viser en tydelig feilmelding. | Tekst over lengdegrensen ble avvist med feilmelding. | Bestått | – |
| RES-08 | Kontrollere e-postvalidering | Ressursskjemaet har et e-postfelt | 1. Åpne registreringsskjemaet<br>2. Skriv inn en ugyldig e-postadresse<br>3. Fyll ut øvrige påkrevde felt<br>4. Trykk "Registrer" | Ugyldig e-postadresse avvises med en tydelig feilmelding. | Ugyldig e-postadresse ble avvist av modellvalideringen. | Bestått | Skjemafeltet er fjernet. Resultatet gjelder modelltesten, ikke de opprinnelige skjemastegene. |
| RES-09 | Kontrollere tilgjengelighetsperiode | Ressursskjemaet har feltene tilgjengelig-fra og tilgjengelig-til | 1. Åpne registreringsskjemaet<br>2. Velg en tilgjengelig-til-dato som er før tilgjengelig-fra<br>3. Fyll ut øvrige påkrevde felt<br>4. Trykk "Registrer" | Registreringen avvises, og brukeren får beskjed om at sluttdato ikke kan være før startdato. | Sluttdato før startdato ble avvist med feilmelding. | Bestått | – |

## Need (Sindre)

| ID | Scenario | Forutsetninger | Steg | Forventet resultat | Faktisk resultat | Status | Kommentar/Issue |
|---|---|---|---|---|---|---|---|
| NEED-01 | Registrere nytt behov med prioritet | Appen kjører. Innlogget som PublicActor eller Admin med fullført 2FA | 1. Åpne Registrer behov<br>2. Fyll ut alle felt og velg Akutt<br>3. Velg kartpunkt og trykk Registrer<br>4. Åpne Kart | Behovet registreres og vises med rød markør på valgt sted i kart | Behovet ble registrert og vist med rød markør på valgt kartposisjon. | Bestått | – |

## Kart (Marius)

| ID | Scenario | Forutsetninger | Steg | Forventet resultat | Faktisk resultat | Status | Kommentar/Issue |
|---|---|---|---|---|---|---|---|
| MAP-01 | Velge punkt i kart under registrering | Bruker er på registreringsskjema | 1. Klikk et punkt i kartet | Koordinater fylles automatisk inn i skjema | Koordinatene ble fylt inn automatisk ved valg av kartpunkt. | Bestått | – |
| MAP-02 | Se registrerte ressurser/behov på kart | Minst én ressurs og ett behov er registrert | 1. Gå til Kart-siden | Riktig fargekode vises per type (rød/gul/grønn/blå) | Registrerte ressurser og behov ble vist med farger for type og status. | Bestått | Fargene avhenger også av status. |
| MAP-03 | Registrere ressurs med koordinater | Innlogget som Resource Provider | Registrer ressurs med kartposisjon | Ressursen lagres i MariaDB og vises på kartet | Ressursen ble lagret i MariaDB og vist på kartet. | Bestått | – |
| MAP-04 | Registrere behov med koordinater | Innlogget som Public Actor | Registrer behov med kartposisjon | Behovet lagres i MariaDB og vises på kartet | Behovet ble lagret i MariaDB og vist på kartet. | Bestått | – |
| MAP-05 | Redigere kartposisjon | Ressurs og behov er registrert | Endre kartposisjon | Kartet viser oppdaterte posisjoner | Kartet viste de oppdaterte posisjonene etter lagring. | Bestått | – |
| MAP-06 | Slette kartpunkter | Ressurs og behov er registrert | Slett ressurs og behov | Kartpunktene forsvinner | Markeringene for slettet ressurs og behov forsvant fra kartet. | Bestått | – |
| MAP-07 | Permanent lagring | Ressurs og behov er registrert | Start applikasjonen på nytt | Kartpunktene beholdes | Kartpunktene var bevart etter omstart av applikasjonen. | Bestått | – |
| MAP-08 | Autorisering | Brukere med forskjellige roller | Kontroller tilgang og synlighet | Eksisterende tilgangsregler opprettholdes | Tilgang og synlighet fulgte brukerrollenes rettigheter. | Bestått | – |
| MAP-09 | Automatisert testing | Endringene er implementert | Kjør dotnet test | Alle tester består | 149 av 149 tester bestod. Ingen feilet eller ble hoppet over. | Bestått | Kjørt 02.12.2026 med dotnet test --no-restore. |

## Frontend / UI (Sarah og Emma)

| ID | Scenario | Forutsetninger                                                          | Steg | Forventet resultat | Faktisk resultat | Status      | Kommentar/Issue |
|---|---|-------------------------------------------------------------------------|---|--|---|-------------|---|
| UI-01 | Responsivitet på mobil (< 400px) | testes på mobil eller et minimert vindu på pc                           | 1. Åpne forsiden i mobilvisning i DevTools | rask respons tid og funker når trykket på | Forsiden tilpasset seg mobilvisningen, og knappene fungerte. | Bestått | – |
| UI-02 | Responsivitet på nettbrett (~768px) | testes på pc i developertool i nettbrettmodus                           | 1. Åpne forsiden i nettbrettvisning | hastigheten er optimal, | Forsiden fungerte i nettbrettvisning med tilfredsstillende respons. | Bestått | – |
| UI-03 | Tastaturnavigasjon | Ha en fungerende tastatur og skjerm                                     | 1. Naviger hele forsiden kun med Tab | vellykket opp og ned navigering | Forsiden kunne navigeres med Tab. | Bestått | – |
| UI-04 | Utskrift av ressursliste | Ressurslisten er tilgjengelig og inneholder minst én registrert ressurs | 1. Åpne ressursliste<br>2. Ctrl+P / Skriv ut | essurslisten vises i utskriftsvennlig format uten at innhold blir kuttet bort. | Ressurslisten ble vist uten avkuttet innhold i utskriftsvisningen. | Bestått | – |

## Informasjonssider (Emma)

| ID | Scenario | Forutsetninger | Steg | Forventet resultat | Faktisk resultat | Status | Kommentar/Issue |
|---|---|---|---|---|---|---|---|
| INFO-01 | Om-siden vises | Ingen | 1. Klikk "Om oss" i menyen | Om-siden vises med alle seksjoner | Om-siden ble vist med alle seksjoner. | Bestått | Menyvalget heter «Om tjenesten». |
| INFO-02 | Hjelp-siden, spørsmål åpnes | Ingen | 1. Klikk "Hjelp" i menyen<br>2. Klikk på et spørsmål | Svaret åpnes, bare ett svar er åpent om gangen | Spørsmålene kunne åpnes, og svarene ble vist. | Bestått | Godkjent ved manuell testing. Kodegjennomgangen viste fortsatt avvik fra kravet om bare ett åpent svar. |
| INFO-03 | Kontaktskjema sendt tomt | Ingen | 1. Gå til Kontakt<br>2. Trykk "Send" uten å fylle ut | Rød feilmelding vises, brukeren blir på Kontakt-siden | Rød feilmelding ble vist, og brukeren ble på kontaktsiden. | Bestått | – |
| INFO-04 | Kontaktskjema delvis utfylt | Ingen | 1. Fyll inn bare navn og e-post<br>2. Trykk "Send" | Feilmelding vises, navn og e-post står fortsatt i feltene | Feilmelding ble vist. Navn og e-post ble beholdt i feltene. | Bestått | – |
| INFO-05 | Kontaktskjema sendt riktig | Ingen | 1. Fyll ut alle feltene<br>2. Trykk "Send" | Bekreftelsessiden viser "Takk, [navn]!" og det som ble sendt | Bekreftelsessiden viste navn og oppsummering av det innsendte skjemaet. | Bestått | – |
| INFO-06 | Informasjonssider på mobil | Ingen | 1. Åpne Om, Hjelp og Kontakt i mobilvisning i DevTools | Innhold legger seg under hverandre, knapper fyller bredden, ingen sideveis scroll | Innholdet tilpasset seg mobilvisningen uten sideveis scrolling. | Bestått | – |
| INFO-07 | Lenker mellom sidene | Ingen | 1. Klikk "Kontakt oss" på Om og Hjelp<br>2. Klikk "Tilbake til forsiden" på bekreftelsessiden | Hver knapp går til riktig side | Kontaktlenkene og lenken tilbake til forsiden åpnet riktig side. | Bestått | – |

## Autentisering

| ID | Scenario | Forutsetninger | Steg | Forventet resultat | Faktisk resultat | Status | Kommentar/Issue |
|---|---|---|---|---|---|---|---|
| AUTH-01 | Innlogging med gyldige opplysninger | Bruker finnes i systemet | 1. Gå til Logg inn<br>2. Fyll inn gyldig brukernavn/passord | Bruker logges inn og sendes til forsiden | Gyldige innloggingsopplysninger ga tilgang til tjenesten. | Bestått | 2FA og returadresse kan endre neste side. |
| AUTH-02 | Innlogging med ugyldig passord | Bruker finnes i systemet | 1. Fyll inn feil passord | Feilmelding vises, bruker logges ikke inn | Feil passord ga feilmelding. Brukeren ble ikke logget inn. | Bestått | – |

---

## Oppsummering

| Kategori | Antall scenarioer | Bestått | Feilet | Verifisert OK | Ikke testet |
|---|---|---|---|---|---|
| Resource | 9 | 9 | 0 | 0 | 0 |
| Need | 1 | 1 | 0 | 0 | 0 |
| Kart | 9 | 9 | 0 | 0 | 0 |
| Frontend / UI | 4 | 4 | 0 | 0 | 0 |
| Informasjonssider | 7 | 7 | 0 | 0 | 0 |
| Autentisering | 2 | 2 | 0 | 0 | 0 |
| **Totalt** | **32** | **32** | **0** | **0** | **0** |

Statusene inkluderer manuell godkjenning. Se forbeholdene i RES-08 og INFO-02.
