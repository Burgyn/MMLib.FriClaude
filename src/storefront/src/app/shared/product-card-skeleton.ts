import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'app-product-card-skeleton',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { 'aria-hidden': 'true' },
  template: `
    <span class="skeleton img"></span>
    <span class="skeleton line w70"></span>
    <span class="skeleton line w45"></span>
  `,
  styles: `
    :host { display: grid; gap: .75rem; }
    .img { aspect-ratio: 1; border-radius: var(--radius-img); }
    .line { height: 1.05rem; }
    .w70 { width: 70%; } .w45 { width: 45%; }
  `,
})
export class ProductCardSkeleton {}
