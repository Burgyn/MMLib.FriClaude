import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LIMITS, TrafficSimulator } from '../../core/traffic-simulator';
import { ChaosPanel } from './chaos-panel';

/** Hidden page (not linked from nav) that runs simulated shoppers from the browser for the talk. */
@Component({
  selector: 'app-ops-traffic',
  imports: [FormsModule, DatePipe, ChaosPanel],
  templateUrl: './traffic.html',
  styleUrl: './ops.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OpsTrafficPage {
  protected readonly sim = inject(TrafficSimulator);
  protected readonly limits = LIMITS;

  protected readonly shoppers = signal(this.sim.settings()?.shoppers ?? 10);
  protected readonly durationMinutes = signal(this.sim.settings()?.durationMinutes ?? 5);
  protected readonly orderPercent = signal(Math.round((this.sim.settings()?.orderProbability ?? 0.3) * 100));

  private readonly now = signal(Date.now());
  protected readonly remaining = computed(() => {
    const end = this.sim.endsAt();
    if (end === null) return null;
    const seconds = Math.max(0, Math.round((end - this.now()) / 1000));
    return `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, '0')}`;
  });

  constructor() {
    const tick = setInterval(() => this.now.set(Date.now()), 1000);
    inject(DestroyRef).onDestroy(() => clearInterval(tick));
  }

  protected start(): void {
    void this.sim.start({
      shoppers: this.shoppers(),
      durationMinutes: this.durationMinutes(),
      orderProbability: this.orderPercent() / 100,
    });
  }

  protected stop(): void {
    this.sim.stop();
  }
}
