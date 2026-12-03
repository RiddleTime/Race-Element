import { DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Meta } from '@angular/platform-browser';

import PostAttributes from '../post-attributes';
import MetaService from './meta.service';

const post: PostAttributes = {
  type: 'guide',
  title: 'Getting Started',
  slug: 'how-to-get-started',
  description: 'How to install the game',
  date: undefined,
};

describe('MetaService', () => {
  let metaService: MetaService;
  let meta: Meta;
  let document: Document;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      providers: [MetaService],
    }).compileComponents();
    metaService = TestBed.inject(MetaService);
    meta = TestBed.inject(Meta);
    document = TestBed.inject(DOCUMENT);
    document.head.innerHTML = '';
    document.title = '';
  });

  it('sets the document title for a guide post', () => {
    metaService.applyArticle(post, 'guide');
    expect(document.title).toBe('Race Element - Guide | Getting Started');
  });

  it('sets the document title for a news post', () => {
    metaService.applyArticle(post, 'news');
    expect(document.title).toBe('Race Element - News | Getting Started');
  });

  it('sets og, description and twitter meta tags', () => {
    metaService.applyArticle(post, 'guide');
    expect(meta.getTag('name="og:title"')?.content).toBe('Race Element - Guide | Getting Started');
    expect(meta.getTag('name="og:description"')?.content).toBe(post.description);
    expect(meta.getTag('name="og:url"')?.content).toBe(
      'https://race.elementfuture.com/guide/how-to-get-started',
    );
    expect(meta.getTag('name="og:type"')?.content).toBe('article');
    expect(meta.getTag('name="description"')?.content).toBe(post.description);
    expect(meta.getTag('name="twitter:title"')?.content).toBe(
      'Race Element - Guide | Getting Started',
    );
    expect(meta.getTag('name="twitter:description"')?.content).toBe(post.description);
    expect(meta.getTag('name="og:image"')?.content).toBe(
      'https://race.elementfuture.com/og-image.png',
    );
    expect(meta.getTag('name="twitter:image"')?.content).toBe(
      'https://race.elementfuture.com/og-image.png',
    );
  });

  it('adds a canonical link pointing to the og:url', () => {
    metaService.applyArticle(post, 'guide');
    const link = document.querySelector('link[rel="canonical"]');
    expect(link?.getAttribute('href')).toBe(
      'https://race.elementfuture.com/guide/how-to-get-started',
    );
  });

  it('updates an existing canonical link instead of duplicating it', () => {
    document.head.innerHTML =
      '<link rel="canonical" href="https://race.elementfuture.com/guide/old-slug" />';
    metaService.applyArticle(post, 'news');
    const links = document.querySelectorAll('link[rel="canonical"]');
    expect(links.length).toBe(1);
    expect(links[0].getAttribute('href')).toBe(
      'https://race.elementfuture.com/news/how-to-get-started',
    );
  });
});
