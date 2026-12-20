# Open Tasks

## DOAJ preparation (issue #182)

Text changes go into both Resources/SharedResource.resx (bg) and Resources/SharedResource.en.resx (en).
Keys shown with contenteditable-for (Welcome_Description, FAQ, contact guidelines) are also in the .resx files.
The .resx wins; the StringResources table is only a fallback for keys missing there, and edit mode is disabled.

### License (CC BY-NC-ND 4.0 -> CC BY-NC 4.0)
- [x] Add the license icon (PNG from the editors): wwwroot/img/CC_BY-NC.png, and CC_BY-NC-ND.png for the older issues.
- [x] Partial Views/Shared/_License.cshtml (linked badge, SiteConstant.LicenseUrl) is rendered in the footer of _Layout and in _About; Views/Shared/_AccessBadges.cshtml (Open Access + license) in the hero and under the details box in Issue/Details. Still to add on the article page once it exists.
- [x] AboutSection_Footer_RowThree: BY-NC-ND -> BY-NC, linked to the license page.
- [x] Views/Shared/Pdfs/Agreement.cshtml: license name and both URLs by-nc-nd -> by-nc.
- [x] wwwroot/docs/en/publication_agreement.doc names BY-NC; wwwroot/docs/bg/publication_agreement.doc has the same text as Views/Shared/Agreement/_Text.bg.cshtml.
- [x] Issues 1-6 keep BY-NC-ND, as printed in them; later issues are BY-NC (SiteConstant.PreviousLicenseLastIssueNumber, used by _License.cshtml in Issue/Details). No License field in the database.

### Open Access
- [x] Partial _OpenAccess.cshtml in the first panel of the Code of Ethics, "The journal" (_Codex.cshtml), closed by default; /#codex-linc opens it (also #codex-team, #codex-author, #codex-reviewer), linked from the footer and the Open Access logo, keys OpenAccess_Title, OpenAccess_Lead, OpenAccess_Description, OpenAccess_License (text from point 2 of issue #182). The bg text is the one from the editors, with "отворен" instead of "свободен" as on the rest of the site. In OpenAccess_Description (en) the sentence about financial barriers is the earlier version from the issue: the newer one is not grammatical.
- [x] AboutSection_Publish_Description: content is free for everyone (not only registered users) and may be used for other lawful noncommercial purposes (as the license says).
- [x] Add the Open Access logo (PNG from the editors): wwwroot/img/partners/Open_Access_logo.png, shown with the partner logos in _Partners.cshtml.

### Copyright
- [x] Delete the unused Copyright_Label resource (both .resx files and SharedResource.Designer.cs). The footer © line is already gone (630a234).
- [ ] Terms.bg.cshtml and Terms.en.cshtml, sections 9.3 and 9.5: add an exception saying published articles stay the authors' property under CC BY-NC 4.0.

### Publication Agreement
- [x] Public page HomeController.PublicationAgreement at /publication-agreement, in the user's language. The text is in Views/Shared/Agreement/_Text.bg.cshtml and _Text.en.cshtml. The old address /docs/publication_agreement.doc redirects to it.
- [x] The signing page sent by email (dossier/{id}/agreement, Views/Dossier/Agreement.cshtml) uses the same text in the user's language.
- [x] The agreement invitation is sent in the author's language: the preferred language of their account, or the dossier language (DossierService.SendAgreementInvitationAsync).
- [ ] When an editor uploads a signed agreement, the confirmation to the author is still in the editor's language (see the todo in DossierService.SaveAgreementAsync).
- [x] The signed PDF is in the language of the page the author signs. The pages and the PDF render the same text (Views/Shared/Agreement); the .doc files must be kept the same by hand.
- [x] Copyright statement with a link to the page in _OpenAccess.cshtml (OpenAccess_Copyright). Links from _Contact.cshtml, Newsletter/_Submit.cshtml, CodexSection_Editors_Content and the footer's "Guidelines & Policies".
- [x] The bg name is "Договор за публикуване" everywhere (site, dossier screens, emails).

### Code of Ethics
- [x] No-fees (APC) statement: CodexSection_Fees in the same panel of _Codex.cshtml, after the Open Access statement (text from point 6 of issue #182, bg text from the editors).
- [x] AI policy: CodexSection_AI_Content, the last item of "The journal" panel (text from point 8 of issue #182; the bg text is from the editors with four corrections).

### StrikePlagiarism
- [x] CodexSection_Authors_Content and the plagiarism point in CodexSection_Editors_Content name the platform, linked to https://strikeplagiarism.com/ (the panel address from issue #182 is only a sign-in form).
- [x] Also in FeaturedSection_Review_Description and Procedure.bg.cshtml / Procedure.en.cshtml.
- [x] The AI policy names "plagiarism analysis" without the platform: the text of the editors is kept as it is.
- [x] StrikePlagiarism logo in _Partners.cshtml.

### Editorial team
- [x] Team_EditorialAssistants_SubTitle (en): "Editorial Assistant" -> "Technical Assistant". The bg value already fits.
- [x] Team_V.Georgieva_Member (en): replace the Cyrillic "А" in "Аssistant Professor".
- [x] _Team.cshtml: institution with a link on every member card, shared by all members (Footer_EditorsAddress_RowOne).

### Issues and articles
- [x] Rename "Issues" to "Archive": NavItem_Portfolio, PortfolioSection_Title.
- [x] "Archive" holds every published issue: the home page section pages through them by 6 (bizland.js) and filters by year, so a separate IssueController.Index page is not needed.
- [x] Current issue in the hero: IndexViewModel.CurrentIssue (latest available by ReleaseDate) with its cover; the first menu item is NavItem_CurrentIssue ("Current issue" / "Текущ брой"), NavItem_Home stays "Home" / "Начало" for the breadcrumbs.
- [ ] Footer suggestions still pick the issue by Max(Id) (ContentService.GetSourceSuggestions): use the same latest-by-ReleaseDate rule.

### Article page (future change, not part of the DOAJ changes)
See issue #187 (application to Web of Science, 2027).

### Scope
- [x] Linguistics, Literature, Education, Culture, Academic book reviews: AboutSection_Goals_Description regrouped under the five areas (editors to confirm keeping media studies and dialogues between the arts); home page meta keywords from HomeIndex_Keywords. Welcome_Description has no scope text.

### Other
- [x] FeaturedSection_Submit_Description (bg and en) links to the technical requirements on test.linc.uni-plovdiv.bg; use a relative /docs/... link.

### Needed from the editors
- [x] License icon, Open Access logo, StrikePlagiarism logo (optional).
- [x] Bulgarian translations: Open Access statement, no-fees text, AI policy, Publication Agreement.
- [x] Each team member's institution and link.
- [ ] Terms 9.3 and 9.5 (exception for the articles), and 9.7 in bg ("електронния магазин" instead of "електронното списание").
- [ ] Legal review of the agreement, the license texts and the terms; which language version of the agreement prevails.
- [ ] Confirm the four corrections in the bg AI policy.
- [ ] Confirm the place of the scope text and the topics in brackets (media studies, dialogues between the arts).
- [ ] Svetla Cherpokova or Cherpokova-Zaharieva (as printed in issue 6).
- [ ] Article pages: the editors ask for them from the next issue, issue #187 plans them for 2027.

## Not covered by tests
- [ ] Changing profile names does not update linked authors: the profile page never calls the author sync, so the feature does not exist yet.
- [ ] Language change on dossier edit: the edit form has no language field.
- [ ] "No DOI for sections": only the source admin list hides it, and that list pages by issue, which puts the seeded issue on its last page.
