import { HttpClient } from '@angular/common/http';
import { Component, computed, effect, inject, input, OnInit, signal } from '@angular/core';
import { form, FormRoot, required, submit } from '@angular/forms/signals';
import { Retirement, RetirementPlan } from '../core/api-types';
import { formatMoney } from '../core/money';
import { Saving } from '../core/saving';
import { whenComplete } from '../core/submission';
import { FIELD } from '../shared/field';
import { NumberInput } from '../shared/number-input';

/** Every number can be empty while it is being typed. */
type PlanModel = { -readonly [Name in keyof RetirementPlan]: number | null };

const FIRST_PLAN: PlanModel = {
  birthYear: null,
  retireAge: 65,
  planToAge: 95,
  yearlySpending: null,
  yearlyBenefits: 19_450,
  benefitsFromAge: 65,
  monthlyContribution: null,
  returnPercent: 4.5,
  inflationPercent: 2.1,
};

const TYPING_PAUSE = 500;

/** Changes are saved while they are made, so trying another age or amount shows its effect right away. */
@Component({
  selector: 'app-plan-form',
  imports: [FIELD, FormRoot, NumberInput],
  templateUrl: './plan-form.html',
})
export class PlanForm implements OnInit {
  readonly retirement = input.required<Retirement>();

  protected readonly model = signal<PlanModel>(FIRST_PLAN);
  protected readonly form = form(
    this.model,
    (path) => {
      required(path.birthYear, { message: 'Enter the year you were born' });
      required(path.retireAge, { message: 'Enter an age' });
      required(path.planToAge, { message: 'Enter an age' });
      required(path.yearlySpending, { message: 'Enter an amount' });
      required(path.yearlyBenefits, { message: 'Enter an amount. Zero is fine' });
      required(path.benefitsFromAge, { message: 'Enter an age' });
      required(path.returnPercent, { message: 'Enter a percentage' });
      required(path.inflationPercent, { message: 'Enter a percentage' });
    },
    {
      submission: whenComplete((plan) => this.saving.submit(plan, this.http.put('/api/retirement', this.model()))),
    },
  );

  protected readonly contributionHint = computed(
    () => `Leave it empty to follow your transfers, ${formatMoney(this.retirement().scheduledPerMonth)} a month`,
  );

  private readonly http = inject(HttpClient);
  private readonly saving = inject(Saving);

  /** What the server already has, so opening the page saves nothing. */
  private sent?: PlanModel;

  constructor() {
    effect((onCleanup) => {
      if (this.model() === this.sent || !this.form().valid()) {
        return;
      }
      const timer = setTimeout(() => this.send(), TYPING_PAUSE);
      onCleanup(() => clearTimeout(timer));
    });
  }

  ngOnInit(): void {
    this.sent = { ...(this.retirement().plan ?? FIRST_PLAN) };
    this.model.set(this.sent);
  }

  private send(): void {
    this.sent = this.model();
    void submit(this.form);
  }
}
