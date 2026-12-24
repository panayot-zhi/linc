# Open Tasks

Checked against the code on 24.12.2026.

## From the editors' answers (the blue text in their document, issue #182)

- [ ] Number of editors: 2 editors-in-chief, 4 editors. _Counts.cshtml shows the number of accounts in each role (ContentService.GetIndexViewModel), not a fixed number. The "Team" section lists 2 editors-in-chief and 6 editors. Waiting for the editors to confirm the number.

## Older tasks

### Code
- [ ] When an editor uploads a signed agreement, the confirmation to the author is still in the editor's language (see the todo in DossierService.SaveAgreementAsync).
- [ ] Footer suggestions still pick the issue by Max(Id) (ContentService.GetSourceSuggestions): use the same latest-by-ReleaseDate rule.
- [ ] Changing profile names does not update linked authors: the profile page never calls the author sync, so the feature does not exist yet.
- [ ] Language change on dossier edit: the edit form has no language field.

### Tests
- [ ] "No DOI for sections" has no test. The source admin list hides the DOI of a section and the create form disables the field; the list pages by issue, which puts the seeded issue on its last page.

### Later
- [ ] A page for each article: issue #187 (application to Web of Science, 2027).
