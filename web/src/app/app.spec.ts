import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { routes } from './app.routes';

describe('App', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideRouter(routes)] });
  });

  it('offers navigation to the dashboard and the planner', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const links = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('nav a')).map(
      (a) => a.textContent?.trim(),
    );

    expect(links).toEqual(['Dashboard', 'Planner', 'Accuracy']);
  });

  it('has no stray text between the navigation links', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const nav = (fixture.nativeElement as HTMLElement).querySelector('nav') as HTMLElement;

    // Found in the browser, invisible to a test that only reads each link: a leftover escape sequence.
    const linkText = Array.from(nav.querySelectorAll('a'))
      .map((a) => a.textContent?.trim())
      .join('');
    expect(nav.textContent?.trim()).toBe(linkText);
  });

  it('credits the data source', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).querySelector('footer')?.textContent).toContain(
      'NESO Carbon Intensity API',
    );
  });
});
