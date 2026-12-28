import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Changes, liveData, together } from './live-data';

const FAILURE = { status: 500, statusText: 'Broken' };

describe('live data', () => {
  let server: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    server = TestBed.inject(HttpTestingController);
  });

  async function answer(url: string, body: object, options?: typeof FAILURE): Promise<void> {
    TestBed.tick();
    server.expectOne(url).flush(body, options);
    // The answer reaches the page a moment after it arrives.
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
  }

  it('drops what came from another address, even when the new one fails', async () => {
    const month = signal('2026-12');
    const data = TestBed.runInInjectionContext(() => liveData<string[]>(() => `/entries/${month()}`));
    await answer('/entries/2026-12', ['Rent']);
    expect(data.value()).toEqual(['Rent']);

    month.set('2026-11');
    expect(data.value()).toBeUndefined();
    await answer('/entries/2026-11', {}, FAILURE);
    expect([data.value(), data.failed()]).toEqual([undefined, true]);
  });

  it('keeps showing the last answer while it loads again after a change', async () => {
    const data = TestBed.runInInjectionContext(() => liveData<string[]>(() => '/goals'));
    await answer('/goals', ['Trip']);

    TestBed.inject(Changes).announce();
    TestBed.tick();
    expect(data.value()).toEqual(['Trip']);
    await answer('/goals', ['Trip', 'Car']);
    expect(data.value()).toEqual(['Trip', 'Car']);
  });

  it('holds data back until what it needs is here, and asks again only for what failed', async () => {
    const data = TestBed.runInInjectionContext(() =>
      together(
        liveData<string[]>(() => '/holdings'),
        liveData<string[]>(() => '/accounts'),
      ),
    );
    await answer('/holdings', ['XEQT']);
    await answer('/accounts', {}, FAILURE);
    expect([data.value(), data.failed()]).toEqual([undefined, true]);

    data.retry();
    TestBed.tick();
    server.expectNone('/holdings');
    await answer('/accounts', []);
    expect([data.value(), data.failed()]).toEqual([['XEQT'], false]);
  });
});
