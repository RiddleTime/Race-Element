import { DOCUMENT, Injectable, inject } from '@angular/core';
import { Meta, Title } from '@angular/platform-browser';

import PostAttributes from '../post-attributes';

const BASE_URL = 'https://race.elementfuture.com';
const OG_IMAGE_URL = `${BASE_URL}/og-image.png`;
const KIND_LABELS: Record<'guide' | 'news', string> = {
  guide: 'Guide',
  news: 'News',
};

@Injectable({ providedIn: 'root' })
export default class MetaService {
  private readonly meta = inject(Meta);
  private readonly title = inject(Title);
  private readonly document = inject(DOCUMENT);

  applyArticle(post: PostAttributes, kind: 'guide' | 'news'): void {
    const pageUrl = `${BASE_URL}/${kind}/${post.slug}`;
    const pageTitle = `Race Element - ${KIND_LABELS[kind]} | ${post.title}`;

    this.title.setTitle(pageTitle);
    this.meta.updateTag({ name: 'og:url', content: pageUrl });
    this.meta.updateTag({ name: 'og:title', content: pageTitle });
    this.meta.updateTag({ name: 'description', content: `${post.description}` });
    this.meta.updateTag({ name: 'og:description', content: `${post.description}` });
    this.meta.updateTag({ name: 'og:type', content: 'article' });
    this.meta.updateTag({ name: 'twitter:title', content: pageTitle });
    this.meta.updateTag({ name: 'twitter:description', content: `${post.description}` });
    this.meta.updateTag({ name: 'og:image', content: OG_IMAGE_URL });
    this.meta.updateTag({ name: 'twitter:image', content: OG_IMAGE_URL });
    this.setCanonical(pageUrl);
  }

  private setCanonical(url: string): void {
    let link = this.document.querySelector<HTMLLinkElement>('link[rel="canonical"]');
    if (link) {
      link.setAttribute('href', url);
      return;
    }
    link = this.document.createElement('link');
    link.setAttribute('rel', 'canonical');
    link.setAttribute('href', url);
    this.document.head.appendChild(link);
  }
}
