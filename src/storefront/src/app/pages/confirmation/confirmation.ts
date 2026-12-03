import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { recallEmail } from '../../core/customer-memory';
import { formatDate, pointsLabel } from '../../core/format';
import { pointsForTotal, tierFor } from '../../core/loyalty-tier';
import { LoyaltyAccount, Order } from '../../core/models';
import { pollUntil } from '../../core/polling';
import { PricePipe } from '../../core/price.pipe';
import { ZrnkoApi } from '../../core/zrnko-api';

interface NavState {
  order?: Order;
  email?: string;
}

@Component({
  selector: 'app-confirmation',
  imports: [RouterLink, PricePipe],
  templateUrl: './confirmation.html',
  styleUrl: './confirmation.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ConfirmationPage implements OnInit {
  private readonly api = inject(ZrnkoApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly navState = (inject(Router).currentNavigation()?.extras.state ?? history.state ?? {}) as NavState;

  readonly id = input.required<string>();

  protected readonly order = signal<Order | null>(this.navState.order ?? null);
  protected readonly loyalty = signal<LoyaltyAccount | null>(null);
  protected readonly invoicePolling = signal(true);
  protected readonly loyaltyPolling = signal(true);
  protected readonly loadFailed = signal(false);

  private readonly email = signal(this.navState.email ?? '');
  private loyaltyStarted = false;

  protected readonly expectedPoints = computed(() => pointsForTotal(this.order()?.total ?? 0));
  protected readonly earned = computed(() => {
    const o = this.order();
    const entry = this.loyalty()?.history.find((h) => h.orderNumber === o?.orderNumber);
    return entry?.points ?? null;
  });
  protected readonly tier = computed(() => {
    const l = this.loyalty();
    return l ? tierFor(l.points) : null;
  });
  protected readonly invoiceHref = computed(() => {
    const url = this.order()?.invoiceUrl;
    return url ? this.api.absoluteUrl(url) : null;
  });

  protected readonly pointsLabel = pointsLabel;
  protected readonly date = formatDate;

  ngOnInit(): void {
    this.pollOrder();
  }

  private pollOrder(): void {
    pollUntil(
      () => this.api.order(this.id()),
      (o) => !!o?.invoiceUrl,
      { intervalMs: 1500, maxAttempts: 24 },
    )
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.invoicePolling.set(false);
          if (!this.order()) this.loadFailed.set(true);
        }),
      )
      .subscribe((o) => {
        if (!o) return;
        this.order.set(o);
        this.pollLoyalty();
      });

    if (this.order()) this.pollLoyalty();
  }

  private pollLoyalty(): void {
    if (this.loyaltyStarted) return;
    const email = this.email() || this.order()?.customerEmail || recallEmail();
    if (!email) {
      this.loyaltyPolling.set(false);
      return;
    }
    this.loyaltyStarted = true;
    const orderNumber = () => this.order()?.orderNumber;
    pollUntil(
      () => this.api.loyalty(email),
      (l) => !!l?.history.some((h) => h.orderNumber === orderNumber()),
      { intervalMs: 1500, maxAttempts: 24 },
    )
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loyaltyPolling.set(false)),
      )
      .subscribe((l) => {
        if (l) this.loyalty.set(l);
      });
  }
}
