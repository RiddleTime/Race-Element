import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideLocationMocks } from '@angular/common/testing';
import { vi } from 'vitest';

const mockGuides = vi.hoisted(() => [
  {
    attributes: {
      title: 'Getting Started',
      description: 'install guide',
      type: 'guide',
      slug: 'how-to-get-started',
    },
    slug: 'how-to-get-started',
    filename: '/src/content/guide/guide-get-started.md',
    content: 'download steps',
  },
  {
    attributes: {
      title: 'Multi Sim',
      description: 'supported games',
      type: 'guide',
      slug: 'multi-sim',
    },
    slug: 'multi-sim',
    filename: '/src/content/guide/guide-multi-sim.md',
    content: 'simulator list',
  },
]);

vi.mock('@analogjs/content', () => ({
  injectContentFiles: () => mockGuides,
}));

import GuidesIndexComponent from './index.page';

describe('Guide index integration', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [GuidesIndexComponent],
      providers: [provideRouter([]), provideLocationMocks()],
    }).compileComponents();
  });

  it('lists all guides by default and filters by title', () => {
    const fixture = TestBed.createComponent(GuidesIndexComponent);
    fixture.detectChanges();
    const el: HTMLElement = fixture.nativeElement;

    expect(el.textContent).toContain('Showing 2 of 2 guides');
    expect(el.textContent).toContain('Getting Started');
    expect(el.textContent).toContain('Multi Sim');

    const input = el.querySelector('#guide-search') as HTMLInputElement;
    input.value = 'multi';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    expect(el.textContent).toContain('Showing 1 of 2 guides');
    expect(el.textContent).toContain('Multi Sim');
    expect(el.textContent).not.toContain('Getting Started');
  });

  it('shows the empty state and clears the search', () => {
    const fixture = TestBed.createComponent(GuidesIndexComponent);
    fixture.detectChanges();
    const el: HTMLElement = fixture.nativeElement;

    const input = el.querySelector('#guide-search') as HTMLInputElement;
    input.value = 'no-match';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    expect(el.textContent).toContain('No guides match');
    const clear = el.querySelector('button') as HTMLButtonElement;
    clear.click();
    fixture.detectChanges();

    expect(el.textContent).toContain('Showing 2 of 2 guides');
  });
});
