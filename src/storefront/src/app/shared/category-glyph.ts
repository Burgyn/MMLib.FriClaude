import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Line glyphs for the four shop categories. */
@Component({
  selector: 'app-category-glyph',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { 'aria-hidden': 'true', style: 'display:inline-block;line-height:0' },
  template: `
    <svg viewBox="0 0 48 48" width="100%" height="100%" fill="none" stroke="currentColor" stroke-width="2.2"
      stroke-linecap="round" stroke-linejoin="round">
      @switch (slug()) {
        @case ('filtrovana') {
          <path d="M10 12h28l-9 15h-10z" /><path d="M19 27v4h10v-4" /><path d="M12 37h24" /><path d="M24 31v6" />
        }
        @case ('caj') {
          <path d="M24 40C12 34 10 20 24 8c14 12 12 26 0 32z" /><path d="M24 14v26" /><path d="M24 22l-5-4M24 29l6-5" />
        }
        @case ('pomocky') {
          <path d="M13 20h20v14a6 6 0 0 1-6 6h-8a6 6 0 0 1-6-6z" /><path d="M33 23h3a4 4 0 0 1 0 8h-3" />
          <path d="M18 9c-2 3 2 4 0 7M24 9c-2 3 2 4 0 7M30 9c-2 3 2 4 0 7" />
        }
        @default {
          <g transform="rotate(-28 24 24)"><ellipse cx="24" cy="24" rx="11" ry="15" /><path d="M24 9c-4 5-4 10 0 15s4 10 0 15" /></g>
        }
      }
    </svg>
  `,
})
export class CategoryGlyph {
  readonly slug = input('');
}
