import { ChangeDetectionStrategy, Component } from '@angular/core';

/** The Zrnko coffee bean mark, drawn in currentColor. */
@Component({
  selector: 'app-bean-mark',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { 'aria-hidden': 'true', style: 'display:inline-block;line-height:0' },
  template: `
    <svg viewBox="0 0 32 32" width="100%" height="100%">
      <g transform="rotate(-28 16 16)">
        <ellipse cx="16" cy="16" rx="9" ry="12.5" fill="currentColor" />
        <path d="M16 4.2c-3.4 4.4-3.4 8 0 11.8s3.4 7.4 0 11.8" stroke="var(--paper, #fff)" stroke-width="1.9"
          fill="none" stroke-linecap="round" />
      </g>
    </svg>
  `,
})
export class BeanMark {}
