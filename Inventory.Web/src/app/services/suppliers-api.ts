import { Service } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Injectable,inject } from '@angular/core';
import {ENDPOINTS} from '../constants';

export interface Supplier{
  id: number,
  name: string
}

@Injectable({ providedIn: 'root' })
export class SuppliersApi {
  private http = inject(HttpClient);

  obtener() {
    return this.http.get<Supplier[]>(ENDPOINTS.suppliers);
  }
}
