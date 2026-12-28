import { Component, computed } from '@angular/core';
import { Overview, Retirement } from '../core/api-types';
import { liveData } from '../core/live-data';
import { Waiting } from '../shared/waiting';
import { CategorySpending } from './category-spending';
import { FirstSteps } from './first-steps';
import { ForecastChart } from './forecast-chart';
import { MonthFigures } from './month-figures';
import { answerFor } from './payday-answer';
import { PaydayLedger } from './payday-ledger';

@Component({
  selector: 'app-overview-page',
  imports: [CategorySpending, FirstSteps, ForecastChart, MonthFigures, PaydayLedger, Waiting],
  templateUrl: './overview-page.html',
})
export class OverviewPage {
  protected readonly data = liveData<Overview>(() => '/api/overview');
  protected readonly retirement = liveData<Retirement>(() => '/api/retirement');

  protected readonly answer = computed(() => {
    const overview = this.data.value();
    return overview && answerFor(overview.untilPay, overview.today);
  });

  protected readonly isSetUp = computed(() => {
    const overview = this.data.value();
    return overview !== undefined && overview.hasAccount && overview.hasPay && overview.hasBill;
  });
}
