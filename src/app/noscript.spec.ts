import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';

// index.html sits two levels above src/app/
const indexHtmlPath = join(dirname(fileURLToPath(import.meta.url)), '..', '..', 'index.html');
const html = readFileSync(indexHtmlPath, 'utf-8');

describe('index.html noscript fallback', () => {
  const bodyStart = html.indexOf('<body>');
  const noscriptStart = html.indexOf('<noscript>');
  const noscriptEnd = html.indexOf('</noscript>');
  const noscriptBlock = html.slice(noscriptStart, noscriptEnd);

  it('contains exactly one noscript block', () => {
    expect(noscriptStart).toBeGreaterThan(-1);
    expect(noscriptEnd).toBeGreaterThan(noscriptStart);
    expect(html.match(/<noscript>/g)?.length).toBe(1);
  });

  it('is placed inside the body', () => {
    expect(noscriptStart).toBeGreaterThan(bodyStart);
    expect(noscriptEnd).toBeLessThan(html.indexOf('</body>'));
  });

  it('tells users that JavaScript is required', () => {
    expect(noscriptBlock).toContain('JavaScript is required');
  });

  it('describes the site and links to GitHub download', () => {
    expect(noscriptBlock).toContain('Solutions for Sim Racing');
  });

  it('links to the latest GitHub download from the Get Started guide', () => {
    expect(noscriptBlock).toContain(
      'href="https://github.com/RiddleTime/Race-Element/releases/latest"',
    );
  });

  it('uses only plain HTML anchors and inline styles (no JavaScript, no Tailwind classes)', () => {
    expect(noscriptBlock).not.toContain('<script');
    expect(noscriptBlock).not.toContain('class="');
  });
});
