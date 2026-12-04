import { UrlSegment } from '@angular/router';

/** File extensions that must be served as static assets, never as the 404 page. */
const STATIC_EXTENSIONS =
  /\.(xml|txt|ico|png|jpe?g|gif|svg|webp|avif|woff2?|ttf|otf|eot|json|map|css|js|webmanifest|pdf)$/i;

/** Named SEO and site files, even if a future change drops the extension check. */
const STATIC_BASENAMES = new Set([
  'sitemap.xml',
  'robots.txt',
  'favicon.ico',
  'og-image.png',
  'manifest.webmanifest',
  'site.webmanifest',
]);

/** True when the path is a static or SEO file the 404 catch-all must not claim. */
export function isStaticAssetPath(input: string | UrlSegment[]): boolean {
  const raw = Array.isArray(input) ? input.map((segment) => segment.path).join('/') : input;
  const path = raw.replace(/^\/+/, '').split('?')[0].split('#')[0].toLowerCase();

  if (!path) {
    return false;
  }

  const base = path.split('/').pop() ?? path;
  if (STATIC_BASENAMES.has(base)) {
    return true;
  }

  return STATIC_EXTENSIONS.test(path);
}

/** canMatch for the not-found route: refuse asset-like URLs so the host can serve the file. */
export function notFoundCanMatch(_route: unknown, segments: UrlSegment[]): boolean {
  return !isStaticAssetPath(segments);
}
