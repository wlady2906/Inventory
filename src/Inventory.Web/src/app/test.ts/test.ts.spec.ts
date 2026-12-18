import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TestTs } from './test.ts';

describe('TestTs', () => {
  let component: TestTs;
  let fixture: ComponentFixture<TestTs>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      declarations: [TestTs],
    }).compileComponents();

    fixture = TestBed.createComponent(TestTs);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
