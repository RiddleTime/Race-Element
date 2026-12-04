import { existsSync, readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, UrlSegment } from '@angular/router';
import { provideLocationMocks } from '@angular/common/testing';
import { isStaticAssetPath, notFoundCanMatch } from './static-asset-paths';
import NotFoundPage from './pages/[...not-found].page';

const SEO_AND_STATIC = [
  'sitemap.xml',
  'robots.txt',
  'favicon.ico',
  'og-image.png',
  'manifest.webmanifest',
  'assets/logo.png',
  'fonts/ConthraxSb.woff2',
];

function segmentsFor(path: string): UrlSegment[] {
  return path
    .replace(/^\/+/, '')
    .split('/')
    .filter(Boolean)
    .map((part) => new UrlSegment(part, {}));
}

describe('not-found must not claim SEO or static files', () => {
  it.each(SEO_AND_STATIC)('rejects %s', (path) => {
    const segments = segmentsFor(path);
    expect(isStaticAssetPath(segments)).toBe(true);
    expect(notFoundCanMatch({}, segments)).toBe(false);
  });

  it('still matches a real missing page', () => {
    const segments = segmentsFor('old-guide-that-moved');
    expect(isStaticAssetPath(segments)).toBe(false);
    expect(notFoundCanMatch({}, segments)).toBe(true);
  });

  it('does not activate the 404 component for sitemap.xml or robots.txt', async () => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          {
            path: '**',
            canMatch: [notFoundCanMatch],
            component: NotFoundPage,
          },
        ]),
        provideLocationMocks(),
      ],
    });

    const router = TestBed.inject(Router);

    expect(await router.navigateByUrl('/sitemap.xml')).toBe(false);
    expect(await router.navigateByUrl('/robots.txt')).toBe(false);
    expect(await router.navigateByUrl('/old-guide-that-moved')).toBe(true);
  });

  it('ships a robots.txt that points at the sitemap', () => {
    const file = resolve(process.cwd(), 'public/robots.txt');
    expect(existsSync(file)).toBe(true);
    expect(readFileSync(file, 'utf8')).toMatch(
      /Sitemap:\s*https:\/\/race\.elementfuture\.com\/sitemap\.xml/,
    );
  });
});
