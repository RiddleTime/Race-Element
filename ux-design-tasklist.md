# Race Element Website — UX & Design Improvement Task List

**Generated:** 2026-11-28
**Site:** race.elementfuture.com
**Stack:** AnalogJS (Angular 22), Tailwind CSS 3, Vite 8, Analog Content Framework
**Theme:** Dark (#141414), orangered accent, custom Conthrax font

---

## Priority Legend

- **P0** — Critical: breaks or severely degrades the experience
- **P1** — High: significant UX/quality gap
- **P2** — Medium: noticeable improvement opportunity
- **P3** — Low: nice-to-have / polish

---

## 1. UX & Information Architecture

### P0 — Critical

- [\u2705] **Create a dedicated landing page (`/`).** Currently `/` silently redirects to `/news`. A proper landing page should feature the product name, a clear value proposition, a hero section with a CTA (download), key features preview, and recent news. Add a new `src/app/pages/index.page.ts` that does NOT redirect, with a rich layout.

- [\u2705] **Add a search feature.** There is no way to search the 24 content articles. Implement a search input in the header (or a dedicated `/search` page) that filters across guides and news by title and content.

- [\u2705] **Add a 404 page.** The `[...not-found].page.ts` is an empty template. It should display a user-friendly "Page Not Found" message with a link back to the home page and a search suggestion.

### P1 — High

- [ ] **Add a mobile navigation menu.** The nav is a simple `flex-wrap` with no hamburger or collapsible menu. On small screens, 4 nav links + social links wrap awkwardly. Add a mobile-friendly menu (hamburger icon) that collapses the nav into a slide-down panel below 768px.

- [ ] **Add breadcrumbs to article pages.** Currently uses a text-based `Guides > Title` pattern in the h1. Replace with proper breadcrumb navigation (`<nav aria-label="breadcrumb">`) using `RouterLink`, so users can click back to the section index.

- [ ] **Add pagination or "load more" to news and guide lists.** All 13 news posts and 11 guides render on a single page. For news, add pagination (e.g., 10 per page) or a "Load More" button. For guides, consider grouping by category.

- [ ] **Add related articles section to post pages.** At the bottom of each guide/news article, show 2–3 related articles (same section or topically similar).

- [\u2705] **Separate the "Features" page from the guide list.** The nav links "Features" to `/guide/features` but it's just one of the guides. Create a dedicated `/features` page that showcases the product's key capabilities with a distinct layout (grid of feature cards, etc.).

- [ ] **Add a table of contents to long guide articles.** Several guides are long-form. Add a TOC sidebar or inline TOC at the top of articles that have 3+ headings, generated from the markdown headings.

### P2 — Medium

- [ ] **Add a "back to top" button.** For long articles, add a floating "↑" button that appears after scrolling past ~400px.

- [ ] **Improve the guide list ordering.** Guides are sorted alphabetically. Sort by importance/relevance instead (e.g., "Get Started" first, "Features" second, then the rest), or add a pinned "Getting Started" card at the top.

- [\u2705] **Add a "Latest News" highlight to the home page.** If a landing page is created, feature the most recent 2–3 news items with a distinct card layout.

- [ ] **Add a reading time estimate to articles.** Compute approximate reading time from word count and display it in the article header or list cards.

### P3 — Low

- [ ] **Add a newsletter/email subscription form.** A simple email capture in the footer would help retain users and notify them of updates.

- [ ] **Add a "back to home" link in the footer.** The footer currently only has the GitHub badge and copyright. Add a link back to the home page.

- [ ] **Add a "Sitemap" link in the footer.** For content-heavy sites, a sitemap link improves discoverability.

---

## 2. Visual Design & Typography

### P0 — Critical

- [ ] **Fix the active nav underline color.** Currently uses `border-[#00E000]` (green) which clashes with the orangered palette. Change to `border-[orangered]` to maintain visual consistency.

### P1 — High

- [\u2705] **Add visual depth and texture to the background.** The page is a flat `#141414`. Add a subtle gradient, noise texture, or radial glow behind the content area to create atmosphere. Consider a dark radial gradient from `#1a1a2e` at center to `#141414` at edges.

- [ ] **Add a hero section with a visual element.** The landing page (once created) should have a hero with a branded visual — e.g., a HUD-style speed graphic, a screenshot of the app in action, or an animated telemetry readout. This makes the site memorable.

- [ ] **Improve typographic contrast between headings and body.** Currently h1–h4 all use similar weights and Conthrax. Differentiate: keep Conthrax for h1 (brand), use a cleaner sans-serif for h2/h3 to reduce visual noise. Or increase size/weight gaps between levels.

- [\u2705] **Add a consistent spacing scale.** Spacing is ad-hoc (`py-3 px-3`, `pt-2`, `pl-3`, `pr-[1em]`). Define a spacing scale (4px base: 1=4px, 2=8px, 3=12px, 4=16px, 6=24px, 8=32px) and apply consistently across components.

- [ ] **Unify border-radius values.** Currently mixes `rounded-lg`, `rounded-tl-xl`, `rounded-br-xl`, `0.3rem`, `0.5rem`, `0.75rem`. Pick 1–2 values (e.g., `rounded-md` for cards, `rounded-lg` for large containers) and apply consistently.

- [ ] **Reduce the brand text-shadow intensity.** The `.hud-title` uses 4 layers of text-shadow, which is heavy. Reduce to 2 layers or use a single `text-shadow` with `filter: drop-shadow()` for cleaner rendering.

- [\u2705] **Add loading/skeleton states for async content.** Article pages use `@if (post | async)` — while loading, the page is blank. Add a skeleton placeholder or spinner that appears while content is loading.

### P2 — Medium

- [ ] **Add hover/focus states to all interactive elements.** Post cards have hover states, but nav links, social links, and footer elements lack consistent hover/focus styling. Add `hover:underline` or `hover:opacity` states to all links.

- [ ] **Add visual distinction between guide and news in list views.** Both use the same card layout. Add a small icon or label (e.g., 📰 for news, 📖 for guide) or a colored left-border accent to differentiate sections at a glance.

- [ ] **Improve the light mode.** Currently only `:root` color, `a:hover`, `button`, and some markdown styles have light mode overrides. Ensure all components (nav, cards, headings, backgrounds) have proper light mode styles.

- [ ] **Add scroll-triggered animations for article content.** Use `IntersectionObserver` or CSS `animation-timeline: view()` to fade in article sections as the user scrolls. Keep subtle (opacity 0→1, translateY 8px→0).

- [ ] **Improve the code block styling.** Currently uses a generic dark bg with syntax colors. Consider using a more distinct code block style — e.g., a left accent border, a header bar with the language name, or a subtle gradient.

### P3 — Low

- [ ] **Add a subtle page-load animation.** Stagger the header, nav, and content with a short `fadeInUp` animation (200–400ms, delay 100ms between elements).

- [ ] **Add micro-interactions to social links.** Icons (not just text) with a subtle scale or color shift on hover would feel more polished.

- [ ] **Add a "featured" or "pinned" badge to the latest news item.** A small "NEW" or "LATEST" badge on the most recent news post in the list.

- [ ] **Add a dark/light mode toggle button.** Currently relies on `prefers-color-scheme`. Add a manual toggle (🌙/☀️) in the header for users who want to override their system preference.

---

## 3. Frontend Code Quality & Performance

### P0 — Critical

- [ ] **Remove `console.log()` from production code.** In `src/app/pages/setup/index.page.ts` line 38: `console.log(this.setupLink)` — this leaks setup links to the browser console. Remove it.

- [ ] **Fix the `post.attributes.date` comparison logic in `src/app/pages/news/index.page.ts`.** The sort comparator has a logic bug: `a.attributes.date < b.attributes.date ? 1 : -1` returns `-1` when dates are equal, which is not a valid comparator result. Add a `===` check to return `0`.

### P1 — High

- [ ] **Extract shared post-card markup into a reusable component.** The guide and news index pages duplicate the same card template. Create a `PostCardComponent` that accepts `title`, `description`, `date?`, `link`, and `type` inputs.

- [ ] **Fix meta tag management pattern.** Both `guide/[slug].page.ts` and `news/[slug].page.ts` use `this.post.forEach(...)` inside `ngOnInit` to set meta tags. This should use the correct `injectContent` API to access the single content object directly. Fix to avoid the `forEach` pattern.

- [✅] **Add `<title>` tag management for article pages.** Currently only `og:title` and `twitter:title` are set. Add `Title` injection to set the document `<title>` for SEO (e.g., "Race Element — Guide: Get Started").

- [✅] **Add `<meta name="description">` tag to article pages.** The og:description is set, but the standard `<meta name="description">` is not. Add it for SEO.

- [ ] **Remove `select-none` from article content.** The h1 and article content use `select-none`, preventing users from selecting/copying text. This is a UX anti-pattern for a content site. Remove `select-none` from article content elements.

- [✅] **Add `aria-label` to the navigation.** The `<nav>` element in `app.component.ts` has no `aria-label`. Add `aria-label="Main navigation"`.

### P2 — Medium

- [ ] **Use `ViewEncapsulation` consistently.** Guide and news article pages use `ViewEncapsulation.None` while the app component uses default. Standardize the approach.

- [ ] **Remove unused CSS classes.** `.card` and `.logo` classes in `styles.css` are defined but not used in any component. Remove them.

- [ ] **Use CSS custom properties (variables) for the color palette.** Define `--color-accent: orangered`, `--color-bg: #141414`, `--color-text: rgba(255,255,255,0.87)` etc. in `:root` and reference them in Tailwind/CSS instead of repeating hex/rgba values.

- [ ] **Add `loading="lazy"` to the GitHub badge image in the footer.** The `img` tag for the shield badge should use `loading="lazy"` to defer loading.

- [ ] **Add `preconnect` hints for external domains.** Add `<link rel="preconnect" href="https://img.shields.io">` in `index.html` for external domains.

### P3 — Low

- [ ] **Add a `noscript` fallback message.** For users with JavaScript disabled, the SPA shows nothing. Add a `<noscript>` block in `index.html` with basic content and links.

- [ ] **Add `content-visibility: auto` to below-fold content.** For performance, add `content-visibility: auto` to article sections that are below the fold.

- [ ] **Add `fetchpriority="low"` to non-critical images.** The shield badge in the footer should have `fetchpriority="low"`.

- [ ] **Consider using `@defer` blocks in Angular for below-fold content.** Angular 20+ supports `@defer` for deferred block rendering.

---

## 4. Accessibility (WCAG)

### P0 — Critical

- [ ] **Add `aria-label` to the main navigation.** `<nav>` without a label is an accessibility gap.
- [ ] **Ensure all interactive elements have visible focus states.** Add `:focus-visible` outlines to nav links, social links, and post cards. Currently only buttons have focus outlines.
- [ ] **Add `lang="en"` to the `<html>` element in `index.html`.**

### P1 — High

- [ ] **Fix color contrast ratios.**
  - Nav links: `text-white/80` on `#141414` — verify contrast is ≥ 4.5:1.
  - Social links: `text-white/70` on `#141414` — may be below 4.5:1.
  - Tagline: `text-white/60` — likely below 4.5:1.
  - h4: `rgba(255,255,255,0.62)` — verify contrast.
  - If any fail, increase opacity or use a lighter color.

- [ ] **Add `role="main"` to the content area.** Wrap the `<router-outlet>` in a `<main>` element for screen reader navigation.

- [ ] **Add `aria-current="page"` to the active nav link.** The `routerLinkActive` class adds a visual style but no ARIA attribute. Add `[attr.aria-current]="isActive ? 'page' : null"`.

- [ ] **Add a skip-to-content link.** Add a visually-hidden `<a class="sr-only" href="#main-content">Skip to content</a>` at the top of the page.

- [ ] **Add `aria-hidden="true"` to decorative elements.** The top orange bar (`h-1 w-full bg-[orangered]`) is decorative. Add `aria-hidden="true"`.

### P2 — Medium

- [ ] **Add `aria-label` to social link items.** The social text links should have `aria-label="GitHub"`, `aria-label="Discord"`, etc.
- [ ] **Ensure proper heading hierarchy.** Ensure each page has exactly one `<h1>`. Currently article pages have the h1 in the header and potentially h1s in the markdown content — verify no duplicate h1s.
- [ ] **Add `role="list"` and `role="listitem"` to article lists** for screen reader navigation.

### P3 — Low

- [ ] **Add a `prefers-reduced-motion` media query.** Wrap all animations in `@media (prefers-reduced-motion: no-preference)`.
- [ ] **Add `aria-live="polite"` to dynamic content areas** like the setup page redirect message.

---

## 5. SEO & Content Strategy

### P0 — Critical

- [\u2705] **Add `og:image` meta tags.** All pages are missing `og:image`. Add a default site image (e.g., a logo/OG card) to root and article pages. This is critical for social sharing.

- [\u2705] **Add `twitter:description` meta tags.** Only `twitter:title` is set. Add `twitter:description` to all pages.

- [\u2705] **Add `twitter:image` meta tags.** Same as og:image, for Twitter/X sharing.

### P1 — High

- [ ] **Add canonical URLs.** Add `<link rel="canonical" href="...">` to all pages to prevent duplicate content issues.
- [ ] **Add structured data (JSON-LD).** Add `Article` schema to news posts and `HowTo` schema to guides. Include author, datePublished, dateModified, headline, image.
- [ ] **Add `author` to post attributes.** Extend `PostAttributes` interface with `author: string` and display it on article pages.
- [ ] **Add `readingTime` to post attributes.** Extend `PostAttributes` with computed reading time, display on list cards and article headers.

### P2 — Medium

- [ ] **Add tags/categories to posts.** Extend `PostAttributes` with `tags: string[]` and add a tag filter UI to list pages.
- [ ] **Add a "pin" or "featured" flag to posts.** Allow marking certain posts as featured/pinned for display priority.
- [ ] **Add RSS feed.** Generate an RSS/Atom feed for news posts.
- [ ] **Improve the sitemap.** Verify `sitemap.xml` includes all pages with proper `lastmod` dates.
- [ ] **Standardize date formatting in content.** Ensure all `date` attributes use ISO format consistently.

### P3 — Low

- [✅] **Add Open Graph `og:type` meta.** Set `og:type: website` or `og:type: article` appropriately.
- [✅] **Add `og:locale` meta.** Set `og:locale: en_US`.
- [✅] **Add `robots` meta for the analytics page.** The `/analytics` page is a functional stub — add `<meta name="robots" content="noindex">` to prevent it from being indexed.
- [✅] **Add `robots` meta for the setup page.** The `/setup` page is a redirect bridge — add `<meta name="robots" content="noindex">`.

---

## 6. Content Quality

### P1 — High

- [ ] **Replace raw HTML in markdown with proper markdown.** Content files use `<a href="..." target="_blank">` inside markdown. Use standard markdown links `[text](url)` instead, which are cleaner and more maintainable.

- [ ] **Add "Last Updated" dates to guide content.** Several guides are likely outdated. Add a `lastUpdated` attribute and display it.

- [ ] **Review and update outdated content.** Some news posts reference old versions (e.g., 2025 review, version 2). Ensure all content reflects the current state of the app.

### P2 — Medium

- [ ] **Add a "Prerequisites" or "Before You Begin" section to guides.** Many guides assume the user has already installed the app. Add a prerequisite callout.

- [ ] **Add callout boxes for tips, warnings, and notes.** Use styled callout blocks (e.g., `> **Note:** ...`) in markdown for better visual hierarchy.

- [ ] **Add screenshots/images to guides.** Several guides reference app features without images. Add relevant screenshots from the app.

### P3 — Low

- [ ] **Add a "Table of Contents" to long guides.** Generate TOC from headings.

- [ ] **Add "Related Guides" links within guide content.** Cross-reference related guides (e.g., "See also: Multi-Sim Guide").

---

## 7. Performance

### P1 — High

- [✅] **Optimize the Conthrax font loading.** The custom font is loaded via `@font-face`. Add `font-display: swap` (or `optional`) to prevent blocking render. Consider also providing a `woff2` version for smaller file size.

- [✅] **Convert the Conthrax font from TTF to WOFF2.** The current `src/fonts/ConthraxSb.ttf` is ~159 KB. Convert it to `.woff2` (expected ~60–80 KB). Update the `@font-face` rule in `src/styles.css` to reference the WOFF2 file instead. This directly reduces the initial page-load asset by ~50%.

- [ ] **Add `preconnect` hints for external domains.** Add `<link rel="preconnect" href="https://img.shields.io">` in `index.html` for external domains.

- [ ] **Minimize the initial bundle size.** The site loads the full Angular + Analog stack. Consider code-splitting: lazy-load the content pages, or use `@defer` blocks for below-fold content.

### P2 — Medium

- [ ] **Add `loading="lazy"` to all content images.** Markdown images in articles should use `loading="lazy"`.

- [ ] **Add `decoding="async"` to images.** For non-critical images, add `decoding="async"`.

- [ ] **Consider server-side rendering optimization.** Verify that SSR is working correctly and hydration is efficient. Check for hydration mismatches.

### P3 — Low

- [ ] **Add `speculative` hints for navigation.** Use `<link rel="prefetch">` for nav links to pre-fetch the next page.

- [✅] **Add `font-palette: dark` to dark mode.** Modern browsers support `font-palette` for automatic font color adjustment.

---

## 8. Architecture & Maintainability

### P1 — High

- [✅] **Create a shared `PostCardComponent`.** Extract the duplicated post card template from guide and news index pages into a reusable component with `@Input` properties.

- [ ] **Create a shared `ArticleHeaderComponent`.** The h1 breadcrumb + title pattern is duplicated in guide and news article pages. Extract into a component.

- [ ] **Create a shared `MetaService`.** Meta tag management is duplicated across article pages. Create a service that handles `og:title`, `og:description`, `og:url`, `twitter:title`, `twitter:description`, `title`, `description`, `canonical`.

### P2 — Medium

- [ ] **Move `PostAttributes` interface to a shared location.** Currently in `src/app/post-attributes.ts`. Consider moving to a shared types file.

- [ ] **Add `type` discriminator to PostAttributes.** Currently `type: string`. Use a union type: `type: 'guide' | 'news' | 'feature'` for better type safety.

- [ ] **Add unit tests for components.** Currently only `app.component.spec.ts` and `socials.component.spec.ts` exist. Add tests for all page components.

- [✅] **Add integration tests for content loading.** Test that `injectContent` and `injectContentFiles` return expected data.

### P3 — Low

- [✅] **Add a `.editorconfig` for consistent code style.**

- [✅] **Apply `.editorconfig` throughout all code files for the app, ensure all files have been neat formatted and match the rules.**

- [✅] **Add ESLint configuration** if not already present.

- [✅] **Add a `.prettierrc` for consistent formatting.**

---

## Summary: Top 10 Priorities

| # | Task | Priority | Category |
|---|------|----------|----------|
| 1 | Create dedicated landing page | P0 | UX |
| 2 | Add search functionality | P0 | UX |
| 3 | Fix nav active color (green → orangered) | P0 | Design |
| 4 | Remove `console.log` from setup page | P0 | Code |
| 5 | Add `og:image` and `twitter:image` meta | P0 | SEO |
| 6 | Fix news sort comparator bug | P0 | Code |
| 7 | Add mobile navigation menu | P1 | UX |
| 8 | Add proper breadcrumbs with ARIA | P1 | UX |
| 9 | Extract shared PostCard and MetaService components | P1 | Architecture |
| 10 | Add loading/skeleton states for async content | P1 | Design |
