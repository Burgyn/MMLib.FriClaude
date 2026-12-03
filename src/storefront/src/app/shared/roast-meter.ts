import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { roastScale } from '../core/format';

/** Five-step roast scale, light to dark, filled up to the product's roast level. */
@Component({
  selector: 'app-roast-meter',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <span class="meter" role="img" [attr.aria-label]="'Stupeň praženia: ' + level()">
      @for (step of steps; track step) {
        <span class="meter__step" [class.is-on]="step <= scale()" [style.--shade]="shades[step - 1]"></span>
      }
    </span>
    @if (showLabel()) {
      <span class="meter__label">{{ level() }}</span>
    }
  `,
  styles: `
    :host { display: inline-flex; align-items: center; gap: .6rem; font-family: var(--font-display); font-size: var(--t-sm); }
    .meter { display: inline-flex; gap: 3px; }
    .meter__step { width: 1.15rem; height: .55rem; border-radius: 99px; background: var(--line); }
    .meter__step.is-on { background: var(--shade); }
  `,
})
export class RoastMeter {
  readonly level = input.required<string>();
  readonly showLabel = input(true);
  protected readonly steps = [1, 2, 3, 4, 5];
  protected readonly shades = ['#c9a46b', '#a87443', '#7f4e2b', '#5a3420', '#2b1b15'];
  protected readonly scale = computed(() => Math.round(roastScale(this.level())));
}
