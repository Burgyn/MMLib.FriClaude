import { HttpErrorResponse } from '@angular/common/http';
import { ProblemDetails } from './models';

export type CheckoutErrorKind = 'out-of-stock' | 'warehouse-down' | 'validation' | 'network' | 'unknown';

export interface UiError {
  kind: CheckoutErrorKind;
  title: string;
  message: string;
}

export function describeCheckoutError(error: unknown): UiError {
  if (error instanceof HttpErrorResponse) {
    const problem = (error.error ?? {}) as ProblemDetails;
    switch (error.status) {
      case 409:
        return {
          kind: 'out-of-stock',
          title: 'Niektorý tovar už nie je na sklade',
          message:
            problem.detail ??
            'Kým si vyberal, niekto bol rýchlejší. Uprav množstvo v košíku alebo vyber inú kávu a objednaj znova.',
        };
      case 503:
      case 502:
      case 504:
        return {
          kind: 'warehouse-down',
          title: 'Sklad momentálne neodpovedá',
          message:
            'Objednávku sme zatiaľ neprijali a nič sme ti nestrhli. Skús ju odoslať znova o pár sekúnd.',
        };
      case 400:
      case 422:
        return {
          kind: 'validation',
          title: 'Skontroluj údaje',
          message: problem.detail ?? problem.title ?? 'Niektoré údaje v objednávke nie sú v poriadku.',
        };
      case 0:
        return {
          kind: 'network',
          title: 'Nepodarilo sa spojiť s obchodom',
          message: 'Skontroluj pripojenie na internet a skús to znova.',
        };
    }
  }
  return {
    kind: 'unknown',
    title: 'Objednávku sa nepodarilo odoslať',
    message: 'Nastala neočakávaná chyba. Skús to znova o chvíľu.',
  };
}
