import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ChaosSettings } from '../../core/models';
import { ZrnkoApi } from '../../core/zrnko-api';

const KEY_STORAGE = 'zrnko.ops.chaosKey';

function readKey(): string {
  try {
    return sessionStorage.getItem(KEY_STORAGE) ?? '';
  } catch {
    return '';
  }
}

/** Warehouse chaos switch (latency + failure rate), shared by /ops and /ops/traffic. */
@Component({
  selector: 'app-chaos-panel',
  imports: [FormsModule, DecimalPipe],
  templateUrl: './chaos-panel.html',
  styleUrl: './ops.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ChaosPanel implements OnInit {
  private readonly api = inject(ZrnkoApi);

  protected readonly key = signal(readKey());
  protected readonly latencyMs = signal(0);
  protected readonly failurePercent = signal(0);
  protected readonly current = signal<ChaosSettings | null>(null);
  protected readonly busy = signal(false);
  protected readonly message = signal<{ ok: boolean; text: string } | null>(null);

  ngOnInit(): void {
    if (this.key()) this.load();
  }

  protected load(): void {
    this.persistKey();
    this.busy.set(true);
    this.api.chaos(this.key()).subscribe({
      next: (s) => this.apply(s, 'Načítané aktuálne nastavenie skladu.'),
      error: (e: unknown) => this.fail(e),
    });
  }

  protected save(settings?: ChaosSettings): void {
    this.persistKey();
    const body: ChaosSettings = settings ?? {
      latencyMs: Math.max(0, Math.round(this.latencyMs())),
      failureRate: Math.min(1, Math.max(0, this.failurePercent() / 100)),
    };
    this.busy.set(true);
    this.api.setChaos(this.key(), body).subscribe({
      next: (s) => this.apply(s ?? body, settings ? 'Chaos vypnutý, sklad beží normálne.' : 'Nastavenie uložené.'),
      error: (e: unknown) => this.fail(e),
    });
  }

  protected reset(): void {
    this.save({ latencyMs: 0, failureRate: 0 });
  }

  private apply(s: ChaosSettings, text: string): void {
    this.busy.set(false);
    this.current.set(s);
    this.latencyMs.set(s.latencyMs);
    this.failurePercent.set(Math.round(s.failureRate * 100));
    this.message.set({ ok: true, text });
  }

  private fail(e: unknown): void {
    this.busy.set(false);
    const status = e instanceof HttpErrorResponse ? e.status : 0;
    const text =
      status === 401 || status === 403
        ? 'Kľúč X-Chaos-Key nesedí.'
        : status === 0
          ? 'Gateway neodpovedá.'
          : `Požiadavka zlyhala (HTTP ${status}).`;
    this.message.set({ ok: false, text });
  }

  private persistKey(): void {
    try {
      sessionStorage.setItem(KEY_STORAGE, this.key());
    } catch {
      /* ignore */
    }
  }
}
