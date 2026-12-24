/** After a failed check, puts focus on the first field that says what is wrong. */
export function focusFirstProblem(body) {
    const marked = body.querySelector('[aria-invalid="true"], [aria-describedby$="-problem"]');
    const field = marked?.matches('input, select, textarea') ? marked : marked?.querySelector('input, select, textarea');
    field?.focus();
}
