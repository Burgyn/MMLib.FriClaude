import { ChangeDetectionStrategy, Component, input, signal } from '@angular/core';

/** Product illustration on its sage tile; falls back to a drawn coffee bag if the blob is unreachable. */
@Component({
  selector: 'app-product-image',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (src() && !failed()) {
      <img [src]="src()" [alt]="alt()" [attr.loading]="eager() ? 'eager' : 'lazy'" (error)="failed.set(true)" />
    } @else {
      <svg viewBox="0 0 200 200" role="img" [attr.aria-label]="alt()">
        <path d="M62 52h76l10 120a8 8 0 0 1-8 9H60a8 8 0 0 1-8-9z" fill="var(--kraft)" />
        <path d="M62 52l6-14h64l6 14" fill="#b8975f" />
        <rect x="72" y="92" width="56" height="44" rx="4" fill="var(--paper)" />
        <g transform="rotate(-28 100 114)"><ellipse cx="100" cy="114" rx="8" ry="11" fill="var(--cherry)" /></g>
      </svg>
    }
  `,
  styles: `
    :host { display: grid; place-items: center; aspect-ratio: 1; background: var(--sage); border-radius: var(--radius-img); overflow: hidden; }
    img, svg { width: 100%; height: 100%; object-fit: contain; }
    svg { width: 70%; }
  `,
})
export class ProductImage {
  readonly src = input<string | null | undefined>('');
  readonly alt = input('');
  readonly eager = input(false);
  protected readonly failed = signal(false);
}
