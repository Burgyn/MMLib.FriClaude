import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

@Component({
  selector: 'app-quantity-stepper',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <button type="button" (click)="changed.emit(value() - 1)" [disabled]="value() <= min()" aria-label="Uber kus">
      <svg viewBox="0 0 16 16" width="14" height="14" aria-hidden="true"><path d="M3 8h10" stroke="currentColor" stroke-width="2" stroke-linecap="round" /></svg>
    </button>
    <output [attr.aria-label]="label()">{{ value() }}</output>
    <button type="button" (click)="changed.emit(value() + 1)" [disabled]="value() >= max()" aria-label="Pridaj kus">
      <svg viewBox="0 0 16 16" width="14" height="14" aria-hidden="true"><path d="M3 8h10M8 3v10" stroke="currentColor" stroke-width="2" stroke-linecap="round" /></svg>
    </button>
  `,
  styles: `
    :host { display: inline-flex; align-items: center; border: 1.5px solid var(--line-strong); border-radius: 999px; height: 3rem; }
    button { display: grid; place-items: center; width: 2.75rem; height: 100%; background: none; border: 0; cursor: pointer; border-radius: 999px; }
    button:hover:not(:disabled) { color: var(--cherry); }
    button:disabled { opacity: .3; cursor: not-allowed; }
    output { min-width: 1.8rem; text-align: center; font-family: var(--font-display); font-weight: 650; font-variant-numeric: tabular-nums; }
  `,
})
export class QuantityStepper {
  readonly value = input.required<number>();
  readonly min = input(1);
  readonly max = input(20);
  readonly label = input('Množstvo');
  readonly changed = output<number>();
}
