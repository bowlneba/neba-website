import { init } from './management-drawer.js';

jest.mock('./management-drawer.js', () => ({ init: jest.fn() }));

describe('management-drawer.start', () => {
    it('starts the drawer behavior when loaded', async () => {
        await import('./management-drawer.start.js');

        expect(init).toHaveBeenCalledTimes(1);
    });
});
