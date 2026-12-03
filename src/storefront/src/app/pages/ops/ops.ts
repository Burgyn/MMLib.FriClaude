import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChaosPanel } from './chaos-panel';

/** Discreet ops page (not linked from nav) to drive the warehouse chaos switch during the talk. */
@Component({
  selector: 'app-ops',
  imports: [ChaosPanel, RouterLink],
  templateUrl: './ops.html',
  styleUrl: './ops.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OpsPage {}
