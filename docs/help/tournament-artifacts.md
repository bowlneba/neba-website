# Tournament Artifacts

Keeps a tournament's files in one place, on the Tournament Portal's **Artifacts** page. A public file also shows on the tournament's page, where anyone can open it.

## Prerequisites

You need `Tournaments.ViewArtifacts` to open the page. It also lets you open every staff-only file. Each action needs its own permission: `Tournaments.UploadArtifacts`, `Tournaments.EditArtifacts` or `Tournaments.DeleteArtifacts`. Admins, webmasters, managers and tournament directors hold them all. A button you have no permission for is not there. See [`docs/policies/README.md`](../policies/README.md).

## Steps

Go to the tournament's page, click **Open in Tournament Portal**, then **Artifacts**.

![The Artifacts page of a tournament](images/tournament-artifacts/artifacts.png)

Files are listed newest first. Click a name to open the file. A PDF or an image opens in the browser. A Word or Excel file downloads.

### Upload a file

1. Click **Upload**.
2. Choose the file: PDF, Word, Excel or image, up to 25 MB. Wait until it says **Uploaded**. To choose another, click **Choose a file** again.
3. Type a name. Bowlers see this as the link text.
4. Choose a category: **Results**, **Financial** or **USBC**.
5. Choose who can see it. It starts as **Staff only**.
6. Choose a squad if the file belongs to one.
7. Click **Upload**.

![The Upload a file dialog](images/tournament-artifacts/upload.png)

### Change a file's details

Click **Edit**, change the name, category, who can see it or the squad, and click **Save changes**. To change the file itself, upload the new one and delete the old one.

![The Edit artifact dialog](images/tournament-artifacts/edit.png)

### Delete a file

Click **Delete** and confirm. The file is gone for good.

![The Delete this artifact question](images/tournament-artifacts/delete.png)

## Files the website makes

When a tournament is completed, the website adds its cut sheet and, once match play has come over, its match play bracket here, as public files "Added ... by BowlNEBA". You can rename them, make them staff only or delete them like any other file. A new import of scores or match play, or completing the tournament again, remakes them and keeps your name and choice of who sees them. A deleted one comes back at the next import. See [Finals reports](finals-reports.md).

The [Prize List](prize-list.md) page saves two files here: a public list and a staff-only USBC copy. **Make prize list** remakes them.

## What bowlers see

Public files show under **Files** on the tournament's page, grouped by category. Staff-only files never show there, not even to staff. Click the **Files** heading to close or open the list.

![Files on a tournament's page](images/tournament-artifacts/public.png)

Check the file before you make it public. Anyone can open it and keep a copy.

## Troubleshooting

| What you see | What it means |
| --- | --- |
| "Choose a file." or "Enter a name." | Fill in what is missing and save again. |
| A message under the file you chose | The upload failed. Check the type and size, remove the file and choose it again. |
| "This may or may not have been saved. Reload and check the list." | The connection failed during a save. Click **Reload**. Upload again only if the file is not there, or you may add it twice. |
| "This is no longer there. Reload to see what changed." | Someone else deleted the file. Click **Reload**. |
| "The artifacts could not be loaded." | Click **Try again**. |
| "This file is not available." | The file was deleted or made staff only, or you are signed out. |
| "The file could not be opened." | Close the tab and try again. |
| "Discard unsaved changes?" | You changed something in a dialog and did not save. |

Deleting a tournament also deletes its files.

## Related

- [Finals reports](finals-reports.md).
- [Prize list](prize-list.md).
- [Delete a tournament](delete-tournament.md).
