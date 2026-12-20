# Open Tasks

## DOAJ preparation (issue #182)

Text changes go into both Resources/SharedResource.resx (bg) and Resources/SharedResource.en.resx (en).
Keys shown with contenteditable-for (Welcome_Description, FAQ, contact guidelines) are also in the .resx files.
The .resx wins; the StringResources table is only a fallback for keys missing there, and edit mode is disabled.

### License (CC BY-NC-ND 4.0 -> CC BY-NC 4.0)
- [x] Add the license icon (PNG from the editors): wwwroot/img/partners/by-nc.eu.png.
- [x] Partial Views/Shared/_License.cshtml (linked badge, SiteConstant.LicenseUrl) is rendered in the footer of _Layout and in _About; Views/Shared/_AccessBadges.cshtml (Open Access + license) in the hero and under the details box in Issue/Details. Still to add on the article page once it exists.
- [x] AboutSection_Footer_RowThree: BY-NC-ND -> BY-NC, linked to the license page.
- [x] Views/Shared/Pdfs/Agreement.cshtml: license name and both URLs by-nc-nd -> by-nc.
- [x] wwwroot/docs/en/publication_agreement.doc names BY-NC; wwwroot/docs/bg/publication_agreement.doc has the same text as Views/Shared/Agreement/_Text.bg.cshtml.
- [ ] Per-issue license: add a License field to ApplicationIssue (migration), default BY-NC for new issues. Issues published before the change keep BY-NC-ND.

### Open Access
- [x] Partial _OpenAccess.cshtml (#open-access) after the featured cards in Home/Index, keys OpenAccess_Title, OpenAccess_Lead, OpenAccess_Description, OpenAccess_License (text from point 2 of issue #182). The bg text is a draft translation: editors to confirm.
- [ ] Rewrite AboutSection_Publish_Description: it says content is free "to its registered users", but downloads are anonymous.
- [x] Add the Open Access logo (PNG from the editors): wwwroot/img/partners/Open_Access_logo.png, shown with the partner logos in _Partners.cshtml.

### Copyright
- [ ] Delete the unused Copyright_Label resource (both .resx files and SharedResource.Designer.cs). The footer © line is already gone (630a234).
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
- [ ] No-fees (APC) statement: a sentence after CodexSection_Description or a new accordion item in _Codex.cshtml (text from point 6 of issue #182, bg translation needed).
- [ ] AI policy: a new accordion item in _Codex.cshtml, keys CodexSection_AI_Title / CodexSection_AI_Content (text from point 8 of issue #182, bg translation needed).

### StrikePlagiarism
- [ ] Link the existing mentions to https://panel.strikeplagiarism.com/#/: CodexSection_Authors_Content and the plagiarism point in CodexSection_Editors_Content.
- [ ] Also mention it in FeaturedSection_Review_Description, Procedure.bg.cshtml / Procedure.en.cshtml and the AI policy.
- [ ] Optional: StrikePlagiarism logo in _Partners.cshtml (logo needed).

### Editorial team
- [ ] Team_EditorialAssistants_SubTitle (en): "Editorial Assistant" -> "Technical Assistant". The bg value already fits.
- [x] Team_V.Georgieva_Member (en): replace the Cyrillic "А" in "Аssistant Professor".
- [ ] _Team.cshtml: institution line with a link on every member card (as in _Board.cshtml), new keys Team_<X>_MemberWork. Editors to confirm each member's institution.

### Issues and articles
- [ ] Rename "Issues" to "Archive": NavItem_Portfolio, PortfolioSection_Title.
- [ ] Re-enable IssueController.Index as a list of all issues (the home page shows only 6) and point "Archive" to it.
- [x] Current issue in the hero: IndexViewModel.CurrentIssue (latest available by ReleaseDate) with its cover; NavItem_Home reads "Current issue" / "Текущ брой".
- [ ] Footer suggestions still pick the issue by Max(Id) (ContentService.GetSourceSuggestions): use the same latest-by-ReleaseDate rule.

### Article page (future change, not part of the DOAJ changes)
- [ ] When a source PDF is uploaded, extract the abstract, keywords and references from it automatically and store them on ApplicationSource (migration).
- [ ] Public SourceController.Details at source/{id}: metadata, DOI, license, "Download PDF" button.
- [ ] Article titles in Issue/Details, Source/Index and the footer suggestions link to the article page instead of the PDF.
- [ ] Outside the code: update the DOIs at Crossref to point to the article pages.

### Scope
- [x] Linguistics, Literature, Education, Culture, Academic book reviews: AboutSection_Goals_Description regrouped under the five areas (editors to confirm keeping media studies and dialogues between the arts); home page meta keywords from HomeIndex_Keywords. Welcome_Description has no scope text.

### Other
- [x] FeaturedSection_Submit_Description (bg and en) links to the technical requirements on test.linc.uni-plovdiv.bg; use a relative /docs/... link.

### Needed from the editors
- [ ] License icon, Open Access logo, StrikePlagiarism logo (optional).
- [ ] Bulgarian translations: Open Access statement, no-fees text, AI policy, Publication Agreement.
- [ ] Each team member's institution and link.

## Not covered by tests
- [ ] Changing profile names does not update linked authors: the profile page never calls the author sync, so the feature does not exist yet.
- [ ] Language change on dossier edit: the edit form has no language field.
- [ ] "No DOI for sections": only the source admin list hides it, and that list pages by issue, which puts the seeded issue on its last page.
