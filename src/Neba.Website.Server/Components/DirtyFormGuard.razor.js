// The site's router runs on the server's first response only, so NavigationLock never hears of a link click or of
// browser Back and Forward. While any DirtyFormGuard is on the page, these listeners hold each such move and ask the
// guards first. They always ask, even for a form that looked clean: a field binds on change, which a click on a link
// raises only as it happens, so the browser does not yet know.
const guards = [];

let isAsking = false;
let isReplaying = false;
let passNextPop = false;
let isQuiet = false;

// Links that open another app and leave the page where it is. The browser may still raise its "leave site?" prompt.
const APP_SCHEMES = ['mailto:', 'otpauth:', 'tel:'];

// How long a confirmed leave, or a click on such a link, keeps the browser's own "leave site?" prompt quiet.
const QUIET_MILLISECONDS = 2000;

function findLink(event) {
    if (event.defaultPrevented || event.button !== 0
        || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) {
        return null;
    }

    const link = event.composedPath().find((element) => element instanceof HTMLAnchorElement);
    const href = link?.getAttribute('href');

    // An in-page link stays on the page. Another site is covered by the browser's own prompt.
    if (!href || href.startsWith('#') || link.hasAttribute('download')
        || (link.target && link.target !== '_self') || link.origin !== window.location.origin) {
        return null;
    }

    return link;
}

function opensAnotherApp(event) {
    const link = event.composedPath().find((element) => element instanceof HTMLAnchorElement);

    return !event.defaultPrevented && APP_SCHEMES.includes(link?.protocol);
}

function quietBrowserPrompt() {
    isQuiet = true;
    setTimeout(() => { isQuiet = false; }, QUIET_MILLISECONDS);
}

function replay(action) {
    isReplaying = true;

    try {
        action();
    } finally {
        isReplaying = false;
    }
}

async function ask(target, move) {
    isAsking = true;

    try {
        for (const guard of [...guards]) {
            let stayAt = null;

            try {
                stayAt = await guard.dotNet.invokeMethodAsync('MayFollow', target);
            } catch {
                // A guard that is gone, or a lost connection, must not trap the person on the page.
            }

            if (stayAt) {
                move.hold(stayAt);
                guard.held = move;
                return;
            }
        }

        move.follow();
    } finally {
        isAsking = false;
    }
}

function onClick(event) {
    if (isReplaying) {
        return;
    }

    if (opensAnotherApp(event)) {
        quietBrowserPrompt();
        return;
    }

    const link = findLink(event);

    if (!link) {
        return;
    }

    // Not stopped, only marked as handled: the router leaves such a click alone, and the portal's drawer still closes.
    event.preventDefault();

    if (isAsking) {
        return;
    }

    // Clicking the same link again keeps whatever the router and the page would have done with the first click.
    const follow = () => replay(() => (link.isConnected ? link.click() : window.location.assign(link.href)));

    ask(link.href, { hold: () => {}, follow, leave: follow });
}

function onPopState(event) {
    if (isReplaying) {
        return;
    }

    if (passNextPop) {
        passNextPop = false;
        return;
    }

    event.stopImmediatePropagation();

    // Pressed again before the guards answered. A second ask would put the page's address back twice, and Leave would
    // then land on the first copy. The answer to the first ask settles both moves.
    if (isAsking) {
        return;
    }

    // Back does not take focus from a field, so what was typed there has not reached the server yet.
    document.activeElement?.blur();

    ask(window.location.href, {
        follow: () => replay(() => window.dispatchEvent(new PopStateEvent('popstate', { state: window.history.state }))),
        // The address has already changed. Putting the page's own back on top leaves the target one step behind,
        // whichever way the person was going.
        hold: (stayAt) => window.history.pushState(null, '', stayAt),
        leave: () => {
            passNextPop = true;
            window.history.back();
        },
    });
}

function onBeforeUnload(event) {
    // The person has just answered our prompt, or the page is staying put. The browser must not ask.
    if (isQuiet) {
        event.stopImmediatePropagation();
    }
}

function start() {
    // Capture on the window runs before the router's click listener on the document.
    window.addEventListener('click', onClick, true);
    // The window's own events run in the order added, so these come through js/navigation-hold.js.
    window.nebaNavigationHold = { popState: onPopState, beforeUnload: onBeforeUnload };
}

function stop() {
    window.removeEventListener('click', onClick, true);
    delete window.nebaNavigationHold;
    isQuiet = false;
    passNextPop = false;
}

export function watch(dotNet) {
    const guard = { dotNet, held: null };

    if (guards.length === 0) {
        start();
    }

    guards.push(guard);

    return {
        leave() {
            const move = guard.held;
            guard.held = null;

            if (!move) {
                return;
            }

            quietBrowserPrompt();
            move.leave();
        },
        stay() {
            guard.held = null;
        },
        dispose() {
            const index = guards.indexOf(guard);

            if (index >= 0) {
                guards.splice(index, 1);
            }

            if (guards.length === 0) {
                stop();
            }
        },
    };
}
