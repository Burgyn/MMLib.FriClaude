import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { CartStore } from '../../core/cart-store';
import { formatWeight } from '../../core/format';
import { Product } from '../../core/models';
import { PricePipe } from '../../core/price.pipe';
import { ZrnkoApi } from '../../core/zrnko-api';
import { CategoryGlyph } from '../../shared/category-glyph';
import { ProductCard } from '../../shared/product-card';
import { ProductCardSkeleton } from '../../shared/product-card-skeleton';
import { ProductImage } from '../../shared/product-image';
import { RoastMeter } from '../../shared/roast-meter';

@Component({
  selector: 'app-home',
  imports: [RouterLink, ProductCard, ProductCardSkeleton, ProductImage, RoastMeter, CategoryGlyph, PricePipe],
  templateUrl: './home.html',
  styleUrl: './home.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HomePage {
  private readonly api = inject(ZrnkoApi);
  private readonly cart = inject(CartStore);

  protected readonly categories = rxResource({ stream: () => this.api.categories() });
  protected readonly products = rxResource({ stream: () => this.api.products() });
  protected readonly justAdded = signal(false);

  protected readonly hero = computed<Product | null>(() => {
    const list = this.products.value() ?? [];
    return (
      list.find((p) => p.categorySlug === 'zrnkova-kava' && p.inStock) ?? list.find((p) => p.inStock) ?? list[0] ?? null
    );
  });

  protected readonly featured = computed(() => {
    const hero = this.hero();
    const list = (this.products.value() ?? []).filter((p) => p.id !== hero?.id);
    const coffees = list.filter((p) => p.categorySlug === 'zrnkova-kava' || p.categorySlug === 'filtrovana');
    return [...coffees, ...list.filter((p) => !coffees.includes(p))].slice(0, 4);
  });

  protected readonly countByCategory = computed(() => {
    const counts = new Map<string, number>();
    for (const p of this.products.value() ?? []) {
      counts.set(p.categorySlug, (counts.get(p.categorySlug) ?? 0) + 1);
    }
    return counts;
  });

  protected readonly weight = formatWeight;

  protected addHero(product: Product): void {
    this.cart.add(product);
    this.justAdded.set(true);
    setTimeout(() => this.justAdded.set(false), 2400);
  }

  protected productsLabel(count: number | undefined): string {
    if (!count) return '';
    if (count === 1) return '1 produkt';
    if (count < 5) return `${count} produkty`;
    return `${count} produktov`;
  }
}
