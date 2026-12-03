import { ChangeDetectionStrategy, Component, DestroyRef, computed, effect, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { Title } from '@angular/platform-browser';
import { ZrnkoApi } from '../../core/zrnko-api';
import { ProductCard } from '../../shared/product-card';
import { ProductCardSkeleton } from '../../shared/product-card-skeleton';

@Component({
  selector: 'app-catalog',
  imports: [RouterLink, ProductCard, ProductCardSkeleton],
  templateUrl: './catalog.html',
  styleUrl: './catalog.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CatalogPage {
  private readonly api = inject(ZrnkoApi);
  private readonly router = inject(Router);
  private readonly title = inject(Title);

  /** Bound from query params. */
  readonly kategoria = input<string | undefined>();
  readonly hladat = input<string | undefined>();

  protected readonly query = signal('');
  private debounce: ReturnType<typeof setTimeout> | undefined;

  protected readonly categories = rxResource({ stream: () => this.api.categories() });
  protected readonly products = rxResource({
    params: () => ({ category: this.kategoria() ?? null, search: this.hladat()?.trim() || null }),
    stream: ({ params }) => this.api.products(params),
  });

  protected readonly activeCategory = computed(
    () => (this.categories.value() ?? []).find((c) => c.slug === this.kategoria()) ?? null,
  );

  protected readonly resultLabel = computed(() => {
    const n = this.products.value()?.length ?? 0;
    if (n === 1) return '1 produkt';
    if (n > 1 && n < 5) return `${n} produkty`;
    return `${n} produktov`;
  });

  constructor() {
    effect(() => this.query.set(this.hladat() ?? ''));
    effect(() => {
      const c = this.activeCategory();
      this.title.setTitle(`${c ? c.name : 'Obchod'} — Zrnko`);
    });
    inject(DestroyRef).onDestroy(() => clearTimeout(this.debounce));
  }

  protected onSearch(value: string): void {
    this.query.set(value);
    clearTimeout(this.debounce);
    this.debounce = setTimeout(() => this.applySearch(), 300);
  }

  protected applySearch(): void {
    clearTimeout(this.debounce);
    const q = this.query().trim();
    void this.router.navigate([], {
      queryParams: { hladat: q || null },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  protected clearSearch(): void {
    this.query.set('');
    this.applySearch();
  }
}
