import { TestBed } from '@angular/core/testing';
import { SuppliersApi } from './suppliers-api';

describe('SuppliersApi', () => {
  let service: SuppliersApi;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(SuppliersApi);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
