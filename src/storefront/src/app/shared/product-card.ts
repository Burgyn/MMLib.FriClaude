import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Product } from '../core/models';
import { PricePipe } from '../core/price.pipe';
import { formatWeight } from '../core/format';
import { ProductImage } from './product-image';

@Component({
  selector: 'app-product-card',
  imports: [RouterLink, ProductImage, PricePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <a class="card" [routerLink]="['/produkt', product().slug]" data-testid="product-card">
      <div class="card__media">
        <app-product-image [src]="product().imageUrl" [alt]="product().name" />
        @if (!product().inStock) {
          <span class="badge" data-testid="out-of-stock">Vypredané</span>
        }
      </div>
      <div class="card__body">
        <h3 class="card__name">{{ product().name }}</h3>
        <p class="card__meta">{{ meta() }}</p>
        @if (product().tastingNotes.length) {
          <p class="card__notes">{{ product().tastingNotes.slice(0, 3).join(', ') }}</p>
        }
        <p class="card__price">{{ product().price | price }}</p>
      </div>
    </a>
  `,
  styles: `
    :host { display: block; }
    .card { display: grid; align-content: start; gap: 1rem; text-decoration: none; height: 100%; }
    .card__media { position: relative; }
    .card__media app-product-image { transition: background-color 220ms var(--ease); }
    .card:hover .card__media app-product-image { background: var(--sage-deep); }
    .badge {
      position: absolute; top: .9rem; left: .9rem; padding: .3rem .75rem; border-radius: 999px;
      background: var(--paper); color: var(--cherry); font-family: var(--font-display); font-weight: 700; font-size: var(--t-xs);
      box-shadow: inset 0 0 0 1.5px var(--cherry);
    }
    .card__body { display: grid; column-gap: .75rem; gap: .2rem; grid-template-columns: 1fr auto; align-items: baseline; }
    .card__name { font-size: var(--t-md); font-stretch: 108%; font-weight: 700; grid-column: 1; text-decoration: underline; text-decoration-color: transparent; text-underline-offset: .2em; text-decoration-thickness: 2px; transition: text-decoration-color 160ms; }
    .card:hover .card__name { text-decoration-color: var(--cherry); }
    .card__price { grid-column: 2; grid-row: 1; font-family: var(--font-display); font-weight: 650; font-variant-numeric: tabular-nums; white-space: nowrap; }
    .card__meta { grid-column: 1 / -1; font-family: var(--font-display); font-size: var(--t-sm); color: var(--roast-soft); }
    .card__notes { grid-column: 1 / -1; font-style: italic; font-size: var(--t-sm); color: var(--roast-soft); }
  `,
})
export class ProductCard {
  readonly product = input.required<Product>();

  protected meta(): string {
    const p = this.product();
    return [p.origin, formatWeight(p.weightGrams)].filter(Boolean).join(', ');
  }
}
