# Question bank

The questions that usually decide how big a module is. Pick the ones that matter for the client in front of you; skip what the notes already answer. Questions are in Danish because most clients are; translate when the conversation is in English.

Each section ends with **Size drivers**: the answers that move the estimate most.

## Lagerstyring (inventory)
- Hvad skal styres: varer på hylden, materialer i bilerne, værktøj, eller flere af dem?
- Ét lager eller flere lokationer (butik, lagerhal, hver varevogn)?
- Skal lageret trækkes automatisk, når en vare bruges på en opgave eller ordre, eller tæller de selv op?
- Skal systemet bestille hjem fra leverandører (indkøbsordrer, minimumsbeholdning, genbestilling), eller er det kun en oversigt?
- Hvor kommer varerne og priserne fra: egen liste, leverandørens prisfil/katalog, eller et andet system?
- Skal lagerværdi og varekøb over i bogføringen (e-conomic, Dinero, Billy …)?
- Stregkoder eller scanning med telefonen?
- Hvor mange varenumre cirka?

**Size drivers:** multiple locations, automatic deduction from jobs, purchasing/reordering, supplier price files, accounting sync.

## WhatsApp / SMS / beskeder
- Skal medarbejderne kunne skrive med kunderne inde fra systemet (fælles indbakke), eller skal systemet kun sende beskeder ud (bekræftelser, påmindelser, "vi er på vej")?
- Ét fælles nummer, eller et nummer pr. medarbejder/afdeling/firma?
- Skal beskeder knyttes til kunden og opgaven, så alle kan se historikken?
- Skal der kunne sendes billeder og filer begge veje?
- Hvem skal svare, og skal beskeder kunne fordeles/tildeles?
- Bruger de WhatsApp Business i dag, og på hvilket nummer? (Et nummer, der allerede bruges i WhatsApp-appen, kan kræve at blive flyttet over til API'et.)

**External costs:** WhatsApp runs through Meta's Business API. Meta charges per conversation/message on top, paid by the client. Each number needs a verified Meta Business account. SMS has a per-message price from the SMS provider.

**Size drivers:** two-way inbox vs. send-only, number of numbers/companies, assignment and history.

## Flere firmaer / afdelinger
- Hvor mange firmaer, og hvordan hænger de sammen (samme ejer, søsterselskaber, franchise, afdelinger)?
- Skal de dele kunder, varer/lager og medarbejdere, eller skal de være helt adskilt, så de ikke kan se hinandens data?
- Skal ledelsen kunne se tal på tværs af firmaerne?
- Hvert firma sin egen bogføring/CVR, eget logo på tilbud og fakturaer, egen mailadresse?
- Kan en medarbejder arbejde i flere firmaer?

**Note:** every external account is set up once per company: Meta/WhatsApp, accounting connection, mail sending domain, payment provider. That setup work repeats for each company no matter how the system itself is shared.

**Size drivers:** shared vs. separated data, cross-company reporting, per-company external accounts.

## Integrationer (accounting, order system, supplier portals …)
- Hvilket system, og hvad skal gå hvilken vej (kun ind, kun ud, begge veje)?
- Hvad skal flyttes konkret: kunder, fakturaer, betalinger, varer, timer, ordrer?
- Hvor tit: med det samme, en gang i døgnet, eller når man trykker?
- Har systemet et åbent API, og har kunden adgang til det? Kræver det et partnerprogram eller et gebyr?

**Ask these three in the meeting for every system** (they decide whether the integration can be priced at all):
1. Hvilket system og hvilket abonnement/pakke har I præcis?
2. Hvem er jeres forhandler eller leverandør (dem vi skal spørge om API-adgang)?
3. Kan I selv oprette en API-bruger eller -nøgle, eller skal leverandøren gøre det?

**Rule:** mark every integration "access unconfirmed" until someone has checked with the vendor. Some vendors only give API access through paid partner programmes, which can make an integration unprofitable or impossible. In the scope brief, give each integration a tier: **A** we have built it before, **B** documented public API but new to us, **C** no API or unknown. A tier C integration is never a fixed price line, only an option after a short clarification. Look each system up with `integration_lookup` (Alpha One MCP) first: the register already holds the tier and what the client must provide for the systems we have met before.

**Size drivers:** two-way sync, number of data types, vendor access.

## Booking / kalender
- Skal kunderne selv booke online, eller er det kun intern planlægning?
- Hvad bookes: møder, besøg, opgaver med varighed, ressourcer (biler, lokaler)?
- Skal det synkronisere med Google/Outlook-kalendere?
- Bekræftelser og påmindelser til kunden (mail, SMS)?

## Tilbud, ordrer og fakturering
- Laver de tilbud i dag, og hvordan (skabelon, Word, andet system)?
- Faste varer/priser eller fritekst pr. opgave?
- Skal kunden kunne godkende tilbuddet digitalt?
- Skal et accepteret tilbud blive til en ordre/opgave og senere en faktura?
- Fakturerer de fra systemet eller fra bogføringen?

## App til medarbejdere i marken
- Skal de bruge det på telefonen ude hos kunden? Er en mobilvenlig hjemmeside nok, eller skal det være en app?
- Hvad skal de kunne derude: se dagens opgaver, registrere tid, tage billeder, få kundens underskrift, trække materialer?
- Skal det virke uden netforbindelse?

## Data fra det gamle system
- Hvad skal med over: kunder, kontakter, historik, åbne opgaver, varer?
- Kan de få et udtræk (Excel/CSV), og hvor mange rækker cirka?
- Skal det gamle system køre videre i en periode?

## Altid
- Hvor mange brugere, og hvilke roller (ejer, kontor, montør, sælger)?
- Hvornår skal det være klar, og er der en bestemt grund til datoen?
- Hvad er det vigtigste at have med i første version, og hvad kan vente?
