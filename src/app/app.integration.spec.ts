import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideLocationMocks } from '@angular/common/testing';
import { AppComponent } from './app.component';

describe('AppComponent integration', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AppComponent],
      providers: [
        provideRouter([
          { path: 'news', component: AppComponent },
          { path: 'guide', component: AppComponent },
          { path: 'features', component: AppComponent },
          { path: 'guide/how-to-get-started', component: AppComponent },
        ]),
        provideLocationMocks(),
      ],
    }).compileComponents();
  });

  it('renders the header, main nav, and socials', () => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    const el: HTMLElement = fixture.nativeElement;

    expect(el.querySelector('.hud-title')?.textContent).toContain('Race Element');
    expect(el.querySelector('nav')?.getAttribute('aria-label')).toBe('Main navigation');

    const navLinks = Array.from(el.querySelectorAll('nav a')).map((a) => a.textContent?.trim());
    expect(navLinks).toEqual(['News', 'Guides', 'Features', 'Download']);

    const socials = Array.from(el.querySelectorAll('app-socials a')).map((a) =>
      a.textContent?.trim(),
    );
    expect(socials).toEqual(['GitHub', 'Discord', 'X', 'Donate']);
  });

  it('marks the active nav item after navigation', async () => {
    const fixture = TestBed.createComponent(AppComponent);
    const router = TestBed.inject(Router);
    fixture.detectChanges();

    await router.navigateByUrl('/features');
    fixture.detectChanges();

    const featuresLink = Array.from(
      fixture.nativeElement.querySelectorAll('nav a') as NodeListOf<HTMLAnchorElement>,
    ).find((a) => a.textContent?.trim() === 'Features');

    expect(featuresLink?.classList.contains('border-b-2')).toBe(true);
    expect(featuresLink?.classList.contains('border-[#00E000]')).toBe(true);
  });
});
