import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { catchError, of, throwError } from 'rxjs';
import { recallEmail, rememberEmail } from '../../core/customer-memory';
import { formatDate, pointsLabel } from '../../core/format';
import { tierFor } from '../../core/loyalty-tier';
import { LoyaltyAccount } from '../../core/models';
import { PricePipe } from '../../core/price.pipe';
import { ZrnkoApi } from '../../core/zrnko-api';
import { BeanMark } from '../../shared/bean-mark';

const EMAIL_RE = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

@Component({
  selector: 'app-account',
  imports: [FormsModule, RouterLink, PricePipe, BeanMark],
  templateUrl: './account.html',
  styleUrl: './account.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountPage {
  private readonly api = inject(ZrnkoApi);

  protected readonly draft = signal(recallEmail());
  protected readonly email = signal<string | null>(null);
  protected readonly emailError = signal(false);

  protected readonly loyalty = rxResource({
    params: () => this.email() ?? undefined,
    stream: ({ params }) =>
      this.api.loyalty(params).pipe(
        catchError((err: unknown) =>
          err instanceof HttpErrorResponse && err.status === 404
            ? of<LoyaltyAccount>({ email: params, points: 0, tier: 'Zrnko', history: [] })
            : throwError(() => err),
        ),
      ),
  });

  protected readonly orders = rxResource({
    params: () => this.email() ?? undefined,
    stream: ({ params }) => this.api.ordersByEmail(params),
  });

  protected readonly tier = computed(() => {
    const l = this.loyalty.value();
    return l ? tierFor(l.points) : null;
  });

  protected readonly sortedOrders = computed(() =>
    [...(this.orders.value() ?? [])].sort((a, b) => (b.placedAt ?? '').localeCompare(a.placedAt ?? '')),
  );

  protected readonly ranks = [1, 2, 3];
  protected readonly pointsLabel = pointsLabel;
  protected readonly date = formatDate;

  protected submit(): void {
    const value = this.draft().trim();
    if (!EMAIL_RE.test(value)) {
      this.emailError.set(true);
      return;
    }
    this.emailError.set(false);
    rememberEmail(value);
    if (this.email() === value) {
      this.loyalty.reload();
      this.orders.reload();
    } else {
      this.email.set(value);
    }
  }

  protected invoiceHref(url: string | null | undefined): string | null {
    return url ? this.api.absoluteUrl(url) : null;
  }
}
