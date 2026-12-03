import '@angular/compiler';
import '@analogjs/vitest-angular/setup-snapshots';
import '@analogjs/vitest-angular/setup-serializers';
import { setupTestBed } from '@analogjs/vitest-angular/setup-testbed';

// jsdom leaves window.scrollTo unimplemented and throws when it is called.
// Router scroll restoration and any remaining scroll calls must be safe in tests.
if (typeof window !== 'undefined') {
  window.scrollTo = () => {};
}

setupTestBed();
