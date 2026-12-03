import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CartStore } from '../../core/cart-store';
import { formatWeight, pointsLabel } from '../../core/format';
import { pointsForTotal } from '../../core/loyalty-tier';
import { PricePipe } from '../../core/price.pipe';
import { ProductImage } from '../../shared/product-image';
import { QuantityStepper } from '../../shared/quantity-stepper';

export const FREE_SHIPPING_FROM = 40;

@Component({
  selector: 'app-cart',
  imports: [RouterLink, ProductImage, QuantityStepper, PricePipe],
  templateUrl: './cart.html',
  styleUrl: './cart.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CartPage {
  protected readonly cart = inject(CartStore);
  protected readonly weight = formatWeight;
  protected readonly freeFrom = FREE_SHIPPING_FROM;
  protected readonly missingForFree = computed(() => Math.max(0, FREE_SHIPPING_FROM - this.cart.total()));
  protected readonly points = computed(() => pointsLabel(pointsForTotal(this.cart.total())));
}
