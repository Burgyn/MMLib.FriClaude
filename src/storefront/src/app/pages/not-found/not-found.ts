import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-not-found',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page container wrap">
      <h1 class="page-title">Túto stránku sme nenašli.</h1>
      <p class="muted">Odkaz je možno starý alebo sa v ňom stratilo písmeno.</p>
      <a class="btn" routerLink="/">Späť na úvod</a>
    </div>
  `,
  styles: `.wrap { display: grid; justify-items: start; gap: 1rem; } .page-title { max-width: 14ch; }`,
})
export class NotFoundPage {}
