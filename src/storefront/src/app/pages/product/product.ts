import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { CartStore } from '../../core/cart-store';
import { formatWeight } from '../../core/format';
import { PricePipe } from '../../core/price.pipe';
import { ZrnkoApi } from '../../core/zrnko-api';
import { ProductImage } from '../../shared/product-image';
import { QuantityStepper } from '../../shared/quantity-stepper';
import { RoastMeter } from '../../shared/roast-meter';

@Component({
  selector: 'app-product',
  imports: [RouterLink, ProductImage, RoastMeter, QuantityStepper, PricePipe],
  templateUrl: './product.html',
  styleUrl: './product.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProductPage {
  private readonly api = inject(ZrnkoApi);
  private readonly title = inject(Title);
  protected readonly cart = inject(CartStore);

  readonly slug = input.required<string>();

  protected readonly product = rxResource({
    params: () => this.slug(),
    stream: ({ params }) => this.api.product(params),
  });
  protected readonly categories = rxResource({ stream: () => this.api.categories() });

  protected readonly quantity = signal(1);
  protected readonly added = signal<number | null>(null);

  protected readonly notFound = computed(() => {
    const err = this.product.error();
    return err instanceof HttpErrorResponse && err.status === 404;
  });

  protected readonly category = computed(() => {
    const p = this.product.value();
    return (this.categories.value() ?? []).find((c) => c.slug === p?.categorySlug) ?? null;
  });

  protected readonly inCart = computed(() => {
    const p = this.product.value();
    return this.cart.lines().find((l) => l.productId === p?.id)?.quantity ?? 0;
  });

  protected readonly weight = formatWeight;

  constructor() {
    effect(() => {
      const p = this.product.value();
      if (p) this.title.setTitle(`${p.name} — Zrnko`);
    });
    effect(() => {
      this.slug();
      this.quantity.set(1);
      this.added.set(null);
    });
  }

  protected add(): void {
    const p = this.product.value();
    if (!p || !p.inStock) return;
    this.cart.add(p, this.quantity());
    this.added.set(this.quantity());
  }
}
