# Open Tasks

## DOAJ preparation (issue #182)

Text changes go into both Resources/SharedResource.resx (bg) and Resources/SharedResource.en.resx (en).
Keys shown with contenteditable-for (Welcome_Description, FAQ, contact guidelines) are also in the .resx files.
The .resx wins; the StringResources table is only a fallback for keys missing there, and edit mode is disabled.

### Publication Agreement
- [ ] When an editor uploads a signed agreement, the confirmation to the author is still in the editor's language (see the todo in DossierService.SaveAgreementAsync).

### Issues and articles
- [ ] Footer suggestions still pick the issue by Max(Id) (ContentService.GetSourceSuggestions): use the same latest-by-ReleaseDate rule.

### Article page (future change, not part of the DOAJ changes)
See issue #187 (application to Web of Science, 2027).

### Changes after the editors' answers (24.12.2026)

Home page, current issue:
- [ ] Move the Open Access and license icons to the left of the cover.
- [ ] Move "Покана за публикуване" / "Call for papers" under the cover.
- [ ] Number of editors: 2 editors-in-chief, 4 editors.
- [ ] Welcome_Description, new text:
  - bg: Научно списание в областта на лингвистиката, литературата, образованието и културата със свободен достъп. Излиза два пъти годишно – през януари и юни, на български и английски език. Ръкописите подлежат на двойно анонимно рецензиране.
  - en: An open access, double-blind peer review journal in linguistics, literature, education and culture, published in Bulgarian and English twice a year – in January and June.

Open Access:
- [ ] bg: "отворен достъп" -> "свободен достъп" wherever it means access to the journal, also "отвореният достъп": CodexSection_Fees, AboutSection_Publish_Description, FeaturedSection_International_Description, Welcome_Description, OpenAccess_Title, OpenAccess_Lead, OpenAccess_Description, Views/Shared/Agreement/_Footnote.bg.cshtml and the bg .doc. English stays "open access".
- [ ] OpenAccess_Description (en), the first sentence: LInC journal provides immediate open access to its content on the principle that making research freely available to readers supports a greater global exchange of knowledge and, by removing financial barriers, fosters collaboration in high-quality academic research.
- [ ] OpenAccess_License: check that it says "any user" / "всеки потребител".

Terms (Terms.bg.cshtml and Terms.en.cshtml):
- [ ] Delete 9.3 and renumber 9.4-9.8 to 9.3-9.7. No other section refers to them.
- [ ] Old 9.7, new 9.6 (bg): "електронния магазин" -> "електронното списание".
- [ ] 2.2, new text:
  - bg: 2.2. Част от Услугите на интернет страницата LINC.UNI-PLOVDIV.BG се предоставят на всички ПОТРЕБИТЕЛИ, без да е необходима предварителна регистрация. Такива са, без да се ограничават до: достъп до и използване, при спазване правилата на настоящите Общи условия, на разнообразни информационни ресурси, достъпни посредством интернет страницата LINC.UNI-PLOVDIV.BG в секции „Текущ брой“, „За списанието“, „Автори“, „Етичен кодекс“, „Архив“, „Екип“, достъп до съдържанието на отделните статии, публикувани в различни броеве на списанието, условията, процедурите и техническите изисквания за приемане, рецензиране и публикуване на текст в списанието, както и други услуги, предоставяни на нерегистрирани ПОТРЕБИТЕЛИ чрез интернет страницата LINC.UNI-PLOVDIV.BG.
  - en: 2.2. Some of the services on the webpage LINC.UNI-PLOVDIV.BG are available to all USERS without the need for prior registration. These include but are not limited to: accessing and using, adhering to these General Terms and Conditions, various information resources accessible through the LINC.UNI-PLOVDIV.BG webpage, in the “Current Issue”, “About”, “Authors”, “Code of Ethics”, “Archive”, “Editorial Team” sections, accessing the content of individual articles published in various issues of the journal, the terms and conditions, procedures, and technical requirements for submission, review, and publication of texts in the journal, as well as other services available to unregistered USERS through the LINC.UNI-PLOVDIV.BG webpage.
- [ ] Old 9.5, new 9.4, new text:
  - bg: 9.4. Правата на интелектуална собственост върху обектите на интелектуална собственост, включително текстовете на интернет страницата, мултимедийното и визуалното съдържание, графичния дизайн и оформлението, търговските марки и брандирането, базите данни и компилациите, софтуера и техническата инфраструктура, разположени на интернет страницата LINC.UNI-PLOVDIV.BG, са обект на закрила съгласно Закона за авторското право и сродните му права и/или Закона за марките и географските означения, принадлежат на Пловдивския университет или на съответно указаното лице, преотстъпило правото на ползване на Пловдивския университет, и не могат да бъдат използвани в нарушение на действащото законодателство.
  - en: 9.4. The intellectual property rights over objects of intellectual property, including the Website Copy, Multimedia and Visuals, Graphic Design and Layout, Trademarks and Branding, Databases and Compilations, Software and Technical Infrastructure, located on the webpage LINC.UNI-PLOVDIV.BG, are subject to protection under the Copyright and Related Rights Act and/or the Trademarks and Geographical Indications Act, belong to Plovdiv University or the respective indicated person who has transferred the right of use to Plovdiv University, and may not be used in violation of the applicable legislation.
- [ ] 10.2 (en): "is bears" -> "bears". The bg text already matches.

Publication Agreement:
- [ ] Use the updated English version from the editors on the page, in the PDF and in the .doc. It says "You retain ownership of all rights under copyright in all versions of the article.", without "and all rights not expressly granted in this agreement".
- [ ] bg text, on the page and in the .doc: "договор" everywhere instead of "споразумение"; the broken sentence in section 7 ("правоприемници. във Ваш интерес"); "заявеявате, че положили"; "INTERPRETATTIONS"; the name is "Интерпретация", as on the rest of the site; the comma at the end of the site link.

StrikePlagiarism:
- [ ] Replace https://strikeplagiarism.com/ with https://e-portal.uni-plovdiv.bg/profile/dashboard in both .resx files, Procedure.bg.cshtml, Procedure.en.cshtml and _Partners.cshtml. It is there to show reviewers of the site what the journal checks with, not for readers.

Scope:
- [ ] AboutSection_Goals_Description, without the topics in brackets:
  - bg: ЛИнК публикува научни статии в областта на **лингвистиката**, **литературата**, **образованието** и **културата**, както и **рецензии на академични книги**.
  - en: LInC publishes research articles in **Linguistics**, **Literature**, **Education** and **Culture**, as well as **Academic book reviews**.

## Not covered by tests
- [ ] Changing profile names does not update linked authors: the profile page never calls the author sync, so the feature does not exist yet.
- [ ] Language change on dossier edit: the edit form has no language field.
- [ ] "No DOI for sections": only the source admin list hides it, and that list pages by issue, which puts the seeded issue on its last page.
