import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideLocationMocks } from '@angular/common/testing';

import { PostCardComponent } from './post-card.component';

describe('PostCardComponent', () => {
  let component: PostCardComponent;
  let fixture: ComponentFixture<PostCardComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PostCardComponent],
      providers: [provideRouter([]), provideLocationMocks()],
    }).compileComponents();

    fixture = TestBed.createComponent(PostCardComponent);
    component = fixture.componentInstance;
    component.title = 'Sample Post';
    component.description = 'Sample description text';
    component.link = ['/news/sample'];
    component.type = 'news';
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('renders title and description and links to the post', () => {
    const el: HTMLElement = fixture.nativeElement;
    expect(el.textContent).toContain('Sample Post');
    expect(el.textContent).toContain('Sample description text');
    const link = el.querySelector('a') as HTMLAnchorElement;
    expect(link.getAttribute('href')).toBe('/news/sample');
  });

  it('omits the date block when no date is provided', () => {
    const el: HTMLElement = fixture.nativeElement;
    const dateParagraphs = el.querySelectorAll('p.text-xs');
    expect(dateParagraphs.length).toBe(0);
  });
});
