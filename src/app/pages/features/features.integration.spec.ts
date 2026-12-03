import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideLocationMocks } from '@angular/common/testing';
import FeaturesPageComponent from './index.page';

describe('Features page integration', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [FeaturesPageComponent],
      providers: [provideRouter([]), provideLocationMocks()],
    }).compileComponents();
  });

  it('renders feature cards, the simulator grid, and the download CTA', () => {
    const fixture = TestBed.createComponent(FeaturesPageComponent);
    fixture.detectChanges();
    const el: HTMLElement = fixture.nativeElement;

    expect(el.textContent).toContain('21 Simulators');
    expect(el.textContent).toContain('HUDs & Plugins');
    expect(el.textContent).toContain('Adaptive Triggers');
    expect(el.textContent).toContain('21 Simulators Supported');

    const logos = el.querySelectorAll('img');
    expect(logos.length).toBe(21);

    const download = Array.from(el.querySelectorAll('a')).find((a) =>
      a.textContent?.includes('Download'),
    );
    expect(download).toBeTruthy();
    expect(download?.getAttribute('href')).toContain('/guide/how-to-get-started');
  });
});
