// The shapes the API sends and expects. Dates are yyyy-MM-dd and money is Canadian dollars.

export type EntryKind = 'income' | 'expense' | 'transfer';
export type EntrySource = 'manual' | 'recurring' | 'import';
export type AccountKind = 'chequing' | 'savings' | 'creditCard' | 'investment';
export type RegisteredPlan = 'none' | 'tfsa' | 'rrsp' | 'fhsa';
export type Cadence = 'weekly' | 'biweekly' | 'twiceAMonth' | 'monthly' | 'quarterly' | 'yearly';

export interface AccountInput {
  readonly name: string;
  readonly institution: string;
  readonly kind: AccountKind;
  readonly plan: RegisteredPlan;
  readonly forRetirement: boolean;
  /** Cash only, because holdings are priced on their own. For a credit card, the amount owed. */
  readonly balance: number;
}

export interface Account extends AccountInput {
  readonly id: string;
  /** Cash and holdings together. For a credit card, the amount owed. */
  readonly balance: number;
  /** The part of the balance the user types in. */
  readonly cash: number;
  readonly confirmedOn: string;
}

export interface Categories {
  readonly expense: readonly string[];
  readonly income: readonly string[];
}

export interface TransactionInput {
  readonly date: string;
  readonly description: string;
  readonly amount: number;
  readonly kind: EntryKind;
  readonly category: string | null;
  readonly accountId: string | null;
  readonly toAccountId: string | null;
}

export interface Transaction extends TransactionInput {
  readonly id: string;
  readonly category: string;
  readonly source: EntrySource;
}

export interface RecurringInput {
  readonly name: string;
  readonly amount: number;
  readonly kind: EntryKind;
  readonly category: string | null;
  readonly cadence: Cadence;
  readonly nextDate: string;
  readonly endDate: string | null;
  readonly secondDay: number | null;
  readonly accountId: string | null;
  readonly toAccountId: string | null;
}

export interface RecurringItem extends Omit<RecurringInput, 'nextDate'> {
  readonly id: string;
  readonly category: string;
  /** Null when the item has ended. */
  readonly nextDate: string | null;
  readonly perMonth: number;
}

export interface GoalInput {
  readonly name: string;
  readonly targetAmount: number;
  readonly targetDate: string | null;
  readonly accountId: string | null;
  readonly savedAmount: number;
}

export interface Goal extends Omit<GoalInput, 'savedAmount'> {
  readonly id: string;
  readonly saved: number;
  readonly neededPerMonth: number | null;
  readonly scheduledPerMonth: number | null;
  readonly finishesOn: string | null;
}

export interface HoldingInput {
  readonly accountId: string;
  readonly symbol: string;
  readonly name: string;
  readonly quantity: number;
  readonly bookCost: number;
  readonly price: number;
}

export interface Holding extends HoldingInput {
  readonly id: string;
  readonly pricedOn: string;
  readonly value: number;
  readonly gain: number;
}

export interface DueItem {
  readonly date: string;
  readonly name: string;
  readonly amount: number;
  readonly kind: EntryKind;
  readonly category: string;
  /** What it does to everyday money. Zero for a card payment. */
  readonly effect: number;
}

export interface ForecastDay {
  readonly date: string;
  readonly balance: number;
  readonly items: readonly DueItem[];
}

export interface UntilPay {
  readonly cash: number;
  readonly cardsOwed: number;
  readonly comingIn: number;
  readonly goingOut: number;
  readonly left: number;
  readonly through: string;
  readonly nextPay: DueItem | null;
}

export interface MonthTotals {
  readonly income: number;
  readonly spent: number;
  readonly saved: number;
}

export interface CategorySpending {
  readonly category: string;
  readonly spent: number;
  readonly limit: number | null;
}

export interface Overview {
  readonly today: string;
  readonly hasAccount: boolean;
  readonly hasPay: boolean;
  readonly hasBill: boolean;
  readonly untilPay: UntilPay;
  readonly forecast: readonly ForecastDay[];
  readonly thisMonth: MonthTotals;
  readonly lastMonthToDate: MonthTotals;
  readonly categories: readonly CategorySpending[];
  readonly netWorth: { readonly assets: number; readonly debts: number; readonly total: number };
}

export interface RetirementPlan {
  readonly birthYear: number;
  readonly retireAge: number;
  readonly planToAge: number;
  readonly yearlySpending: number;
  readonly yearlyBenefits: number;
  readonly benefitsFromAge: number;
  /** Null follows the transfers that are scheduled into retirement accounts. */
  readonly monthlyContribution: number | null;
  readonly returnPercent: number;
  readonly inflationPercent: number;
}

export interface RetirementPoint {
  readonly age: number;
  readonly balance: number;
}

export interface RetirementProjection {
  readonly atRetirement: number;
  readonly needed: number;
  readonly contributionNeeded: number | null;
  readonly runsOutAtAge: number | null;
  readonly points: readonly RetirementPoint[];
}

export interface Retirement {
  readonly plan: RetirementPlan | null;
  readonly projection: RetirementProjection | null;
  readonly currentYear: number;
  readonly saved: number;
  readonly accountCount: number;
  readonly scheduledPerMonth: number;
}

export type RowStatus = 'new' | 'imported' | 'maybeRecorded';

export interface ImportRow {
  readonly date: string;
  readonly description: string;
  /** Above zero for money in. */
  readonly amount: number;
  readonly category: string;
  readonly key: string;
}

export interface PreviewRow extends ImportRow {
  readonly status: RowStatus;
}

export interface ImportPreview {
  readonly sourceAccounts: readonly string[];
  readonly sourceAccount: string | null;
  readonly skipped: number;
  readonly rows: readonly PreviewRow[];
}

export interface ImportResult {
  readonly added: number;
  readonly alreadyThere: number;
}
