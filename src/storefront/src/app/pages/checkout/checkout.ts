import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { CartStore } from '../../core/cart-store';
import { recallEmail, rememberEmail } from '../../core/customer-memory';
import { pointsLabel } from '../../core/format';
import { UiError, describeCheckoutError } from '../../core/http-errors';
import { pointsForTotal } from '../../core/loyalty-tier';
import { PricePipe } from '../../core/price.pipe';
import { ZrnkoApi } from '../../core/zrnko-api';

@Component({
  selector: 'app-checkout',
  imports: [ReactiveFormsModule, RouterLink, PricePipe],
  templateUrl: './checkout.html',
  styleUrl: './checkout.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CheckoutPage {
  private readonly api = inject(ZrnkoApi);
  private readonly router = inject(Router);
  protected readonly cart = inject(CartStore);

  protected readonly form = inject(NonNullableFormBuilder).group({
    customerName: ['', [Validators.required, Validators.maxLength(120)]],
    customerEmail: [recallEmail(), [Validators.required, Validators.email, Validators.maxLength(200)]],
    street: ['', [Validators.required, Validators.maxLength(200)]],
    city: ['', [Validators.required, Validators.maxLength(100)]],
    zip: ['', [Validators.required, Validators.pattern(/^\d{3}\s?\d{2}$/)]],
  });

  protected readonly submitting = signal(false);
  protected readonly error = signal<UiError | null>(null);
  protected readonly points = computed(() => pointsLabel(pointsForTotal(this.cart.total())));

  protected invalid(name: keyof typeof this.form.controls): boolean {
    const c = this.form.controls[name];
    return c.invalid && (c.touched || c.dirty);
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    if (this.cart.isEmpty() || this.submitting()) return;

    const v = this.form.getRawValue();
    const email = v.customerEmail.trim();
    this.submitting.set(true);
    this.error.set(null);

    this.api
      .createOrder({
        customerEmail: email,
        customerName: v.customerName.trim(),
        address: { street: v.street.trim(), city: v.city.trim(), zip: v.zip.replace(/\s/g, '') },
        lines: this.cart.lines().map((l) => ({ productId: l.productId, quantity: l.quantity })),
      })
      .subscribe({
        next: (order) => {
          rememberEmail(email);
          this.cart.clear();
          void this.router.navigate(['/objednavka', order.id], { state: { order, email } });
        },
        error: (err: unknown) => {
          this.submitting.set(false);
          this.error.set(describeCheckoutError(err));
          setTimeout(() =>
            document.querySelector('[data-testid="checkout-error"]')?.scrollIntoView({ block: 'center', behavior: 'smooth' }),
          );
        },
      });
  }
}
