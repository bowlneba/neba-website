# Management Portal design and ideas

Static pages. Open [index.html](index.html) in a browser. **Keep this folder:** the dashboards are the idea list for later modules, so do not clear it out with finished plans when a release merges to `main`.

Every person and number is made up. Group and module names are placeholders. Colors and type come from `src/Neba.Website.Server/wwwroot/neba_theme.css`, which each page links. `portal.js` is scaffolding for the mockups and is not how the portal is built.

## What was chosen for #293

| Part | Chosen | Page |
| --- | --- | --- |
| Frame | A, navy sidebar | any page with `?shell=a` |
| Home | 1, ledger | `home-1.html` |
| List page | 1, dense table. For lists people work through one by one, 2, list beside the work | `list-1.html`, `list-2.html` |
| Create button | In the page header, not floating | `create-button.html` |
| Record page | 1, facts beside the work. For work with steps, 2, stages across the top | `detail-1.html`, `detail-2.html` |
| Blocked action | Reason beside the button for one reason, a bar above the work for several | `blocked-actions.html` |
| No access | Gutter ball. Used on the site's other error pages too | `no-access.html`, `error-pages.html` |

The pages not chosen stay for reference.

## Ideas for later

Nothing here is planned until a ticket says so. "Needs" is what the website does not have today.

| Idea | Page | Could ship with | Needs |
| --- | --- | --- | --- |
| **Season overview** | `dash-season.html` | Any release. Most of its data is on the website now, so it is the easiest to pick up | Entry counts before a tournament is bowled |
| **Tax season** | `dash-tax-season.html` | The release after v1.5.0, or late in it as a page in the tax module | The results of #297, #298 and #299 |
| **System health** | `dash-system.html` | With or after #303, which brings background jobs and clear cache in | Reading job history and failed emails through the API |
| **Tournament day** | `dash-tournament-day.html` | Check-in and scoring, when they leave the management software | Registration, check-in, lane assignments. First settle whether tournament work lives in this portal |
| **Membership** | `dash-members.html` | Online membership and renewals | New and renewed counts by date. Memberships themselves are on the website |
| **Work queue by due date** | `dash-work-queue.html` | A second version of Home, once there are enough modules to need sorting | Due dates and owners on waiting work |
| **One home, four roles** | `dash-roles.html` | When Tournament Directors or Journalists get a module | Modules for those roles |
| **Calendar home** | `dash-calendar.html` | With the season overview | Deadlines kept as data |
| **Morning brief** | `dash-brief.html` | As a daily email before it is a page | Text built from several modules' counts |
| **Overhead monitor** | `dash-monitor.html` | A screen at an office or an event | Nothing new beyond the modules it counts |

When one is picked up, start its ticket from the page and check the data in "Needs" first.
