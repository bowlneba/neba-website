// Loaded before blazor.web.js, and not as a module, so that it runs first. Listeners on the window run in the order
// they were added: to hold a Back or Forward before the router acts on it, ours has to be there before the router's.
// DirtyFormGuard.razor.js supplies window.nebaNavigationHold while a guard is on the page.
window.addEventListener('popstate', (event) => window.nebaNavigationHold?.popState(event));
window.addEventListener('beforeunload', (event) => window.nebaNavigationHold?.beforeUnload(event));
