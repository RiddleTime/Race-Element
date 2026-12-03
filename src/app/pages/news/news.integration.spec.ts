import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideLocationMocks } from '@angular/common/testing';
import { vi } from 'vitest';

const mockNews = vi.hoisted(() => [
  {
    attributes: {
      title: 'Alpha News',
      description: 'first item',
      type: 'news',
      slug: 'alpha',
      date: '2025-01-01',
    },
    slug: 'alpha',
    filename: '/src/content/news/alpha.md',
    content: 'alpha body',
  },
  {
    attributes: {
      title: 'Beta News',
      description: 'second item',
      type: 'news',
      slug: 'beta',
      date: '2025-02-01',
    },
    slug: 'beta',
    filename: '/src/content/news/beta.md',
    content: 'beta body',
  },
]);

vi.mock('@analogjs/content', () => ({
  injectContentFiles: () => mockNews,
}));

import NewsIndexComponent from './index.page';

describe('News index integration', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [NewsIndexComponent],
      providers: [provideRouter([]), provideLocationMocks()],
    }).compileComponents();
  });

  it('lists all news by default and filters by title', () => {
    const fixture = TestBed.createComponent(NewsIndexComponent);
    fixture.detectChanges();
    const el: HTMLElement = fixture.nativeElement;

    expect(el.textContent).toContain('Showing 2 of 2 news articles');
    expect(el.textContent).toContain('Alpha News');
    expect(el.textContent).toContain('Beta News');

    const input = el.querySelector('#news-search') as HTMLInputElement;
    input.value = 'alpha';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    expect(el.textContent).toContain('Showing 1 of 2 news articles');
    expect(el.textContent).toContain('Alpha News');
    expect(el.textContent).not.toContain('Beta News');
  });

  it('shows the empty state and clears the search', () => {
    const fixture = TestBed.createComponent(NewsIndexComponent);
    fixture.detectChanges();
    const el: HTMLElement = fixture.nativeElement;

    const input = el.querySelector('#news-search') as HTMLInputElement;
    input.value = 'no-match';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    expect(el.textContent).toContain('No news articles match');
    const clear = el.querySelector('button') as HTMLButtonElement;
    clear.click();
    fixture.detectChanges();

    expect(el.textContent).toContain('Showing 2 of 2 news articles');
    expect(el.textContent).toContain('Beta News');
  });
});
