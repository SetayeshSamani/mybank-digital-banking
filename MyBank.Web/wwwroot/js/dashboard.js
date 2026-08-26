(() => {
    const root = document.querySelector('[data-dashboard]');
    if (!root) return;

    const state = { dashboard: null, action: null };
    const modal = document.querySelector('[data-modal-backdrop]');
    const modalTitle = document.querySelector('[data-modal-title]');
    const modalFields = document.querySelector('[data-modal-fields]');
    const modalHint = document.querySelector('[data-modal-hint]');
    const actionForm = document.querySelector('[data-action-form]');
    const submitButton = document.querySelector('[data-submit-button]');
    const csrf = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
    const inlineMode = root.dataset.actionMode === 'inline';
    const currentLocale = () => window.MyBankI18n?.getLanguage() === 'en' ? 'en-US' : 'fa-IR-u-nu-latn';
    const t = value => window.MyBankI18n?.t(value) ?? value;

    const money = value => new Intl.NumberFormat('en-US').format(Number(value || 0));
    const date = value => new Intl.DateTimeFormat(currentLocale(), {
        year: 'numeric', month: 'short', day: 'numeric', hour: '2-digit', minute: '2-digit'
    }).format(new Date(value));
    const shortDate = value => new Intl.DateTimeFormat(currentLocale(), {
        year: 'numeric', month: '2-digit', day: '2-digit'
    }).format(new Date(value));
    const escapeHtml = value => String(value ?? '')
        .replaceAll('&', '&amp;').replaceAll('<', '&lt;')
        .replaceAll('>', '&gt;').replaceAll('"', '&quot;').replaceAll("'", '&#039;');
    const digitsOnly = value => String(value ?? '').replace(/\D/g, '');

    async function api(url, options = {}) {
        const headers = { 'Accept': 'application/json', ...(options.headers || {}) };
        if (options.body) {
            headers['Content-Type'] = 'application/json';
            if (csrf) headers['X-CSRF-TOKEN'] = csrf;
        }

        const response = await fetch(url, { credentials: 'same-origin', ...options, headers });
        const contentType = response.headers.get('content-type') || '';
        const payload = contentType.includes('application/json') ? await response.json() : null;

        if (!response.ok) {
            const validationMessage = payload?.errors
                ? Object.values(payload.errors).flat().join(' ')
                : null;
            throw new Error(payload?.message || validationMessage || 'در انجام درخواست خطایی رخ داد.');
        }

        return payload;
    }

    async function post(url, body) {
        return api(url, { method: 'POST', body: JSON.stringify(body) });
    }

    async function loadDashboard(showSuccess) {
        try {
            const response = await api('/api/dashboard');
            state.dashboard = response.data;
            render();
            if (showSuccess) toast(showSuccess);
        } catch (error) {
            toast(error.message, true);
        }
    }

    function render() {
        const dashboard = state.dashboard;
        if (!dashboard) return;

        const fullName = `${dashboard.user.firstName} ${dashboard.user.lastName}`;
        setText('[data-user-name]', fullName);
        setText('[data-user-email]', dashboard.user.email);
        setText('[data-first-name]', dashboard.user.firstName);
        setText('[data-user-avatar]', dashboard.user.firstName.slice(0, 1));
        setText('[data-total-balance]', money(dashboard.totalBalance));
        setText('[data-account-count]', money(dashboard.accounts.length));
        setText('[data-loan-count]', money(dashboard.activeLoanCount));
        setText('[data-cheque-count]', money(dashboard.availableChequeCount));
        setText('[data-today]', new Intl.DateTimeFormat(currentLocale(), {
            weekday: 'long', day: 'numeric', month: 'long', year: 'numeric'
        }).format(new Date()));

        renderAccounts(dashboard.accounts);
        renderTransactions(dashboard.transactions);
        renderLoans(dashboard.loans);
        renderCheques(dashboard.cheques);
    }

    function renderAccounts(accounts) {
        const target = document.querySelector('[data-account-list]');
        if (!target) return;

        if (!accounts.length) {
            target.innerHTML = '<div class="empty-state">هنوز حسابی افتتاح نکرده‌اید.</div>';
            return;
        }

        target.innerHTML = accounts.map(account => {
            const cardText = account.card
                ? `کارت •••• ${escapeHtml(account.card.cardNumber.slice(-4))}`
                : 'بدون کارت بانکی';
            const cardAction = account.card
                ? `<small>${cardText}</small>`
                : `<button type="button" data-issue-card="${account.id}">درخواست کارت ←</button>`;

            return `<article class="account-card account-card-link" data-account-details="/accounts/${account.id}" tabindex="0" role="link" aria-label="مشاهده جزئیات ${escapeHtml(account.typeTitle)}">
                <div class="account-card-header">
                    <span class="account-type">${escapeHtml(account.typeTitle)}</span>
                    <span class="account-badge">فعال</span>
                </div>
                <span class="account-balance-label">موجودی قابل برداشت</span>
                <div class="account-balance">${money(account.balance)} <small>تومان</small></div>
                <div class="account-number">${escapeHtml(account.accountNumber)}</div>
                <div class="account-card-footer">
                    ${cardAction}
                    <button type="button" data-open-action="transfer" data-account-id="${account.id}">انتقال وجه ←</button>
                </div>
            </article>`;
        }).join('');
    }

    function renderTransactions(transactions) {
        const target = document.querySelector('[data-transaction-list]');
        if (!target) return;
        if (!transactions.length) {
            target.innerHTML = '<div class="empty-state">تراکنشی برای نمایش وجود ندارد.</div>';
            return;
        }

        target.innerHTML = transactions.map(item => `<article class="transaction-row ${item.isIncoming ? 'incoming' : ''}">
            <span class="transaction-icon">${item.isIncoming ? '↙' : '↗'}</span>
            <div class="transaction-info">
                <strong>${escapeHtml(item.typeTitle)}</strong>
                <small>${escapeHtml(item.description)} · ${escapeHtml(item.referenceNumber)}</small>
            </div>
            <div class="transaction-amount">
                <strong>${item.isIncoming ? '+' : '−'} ${money(item.amount)}</strong>
                <small>${date(item.createdAt)}</small>
            </div>
        </article>`).join('');
    }

    function renderLoans(loans) {
        const target = document.querySelector('[data-loan-list]');
        if (!target) return;
        if (!loans.length) {
            target.innerHTML = '<div class="empty-state">وام فعالی ندارید.</div>';
            return;
        }

        target.innerHTML = loans.map(loan => {
            const progress = loan.principalAmount
                ? Math.round((loan.principalAmount - loan.remainingAmount) / loan.principalAmount * 100)
                : 100;
            const active = loan.status === 1;
            return `<article class="loan-card">
                <header><strong>وام ${money(loan.installmentCount)} ماهه</strong><span class="status-pill ${active ? '' : 'paid'}">${active ? 'فعال' : 'تسویه‌شده'}</span></header>
                <div class="loan-amount"><strong>${money(loan.remainingAmount)}</strong><small>مانده از ${money(loan.principalAmount)} تومان</small></div>
                <div class="progress"><i style="width:${Math.min(100, Math.max(0, progress))}%"></i></div>
                <div class="loan-footer"><span>قسط بعدی: ${money(Math.min(loan.installmentAmount, loan.remainingAmount))} تومان</span>${active ? `<button type="button" data-pay-loan="${loan.id}">پرداخت قسط</button>` : ''}</div>
            </article>`;
        }).join('');
    }

    function renderCheques(cheques) {
        const target = document.querySelector('[data-cheque-list]');
        if (!target) return;
        if (!cheques.length) {
            target.innerHTML = '<tr><td colspan="5" class="empty-state">هنوز دسته‌چکی صادر نشده است.</td></tr>';
            return;
        }

        target.innerHTML = cheques.map(cheque => `<tr>
            <td dir="ltr">${escapeHtml(cheque.serialNumber)}</td>
            <td dir="ltr">${escapeHtml(cheque.accountNumber)}</td>
            <td>${cheque.amount > 0 ? `${money(cheque.amount)} تومان` : '—'}</td>
            <td><span class="status-pill ${cheque.status === 3 ? 'paid' : ''}">${escapeHtml(cheque.statusTitle)}</span></td>
            <td>${cheque.status === 2 ? `<button type="button" data-clear-cheque="${cheque.id}">پاس‌کردن</button>` : '—'}</td>
        </tr>`).join('');
    }

    const actionDefinitions = {
        'create-account': {
            title: 'افتتاح حساب جدید', endpoint: '/api/accounts',
            hint: 'برای هر کد ملی تنها یک حساب جاری قابل افتتاح است.',
            fields: () => `${selectField('type', 'نوع حساب', [
                [1, 'حساب جاری'], [2, 'حساب قرض‌الحسنه'], [3, 'سپرده کوتاه‌مدت'], [4, 'سپرده بلندمدت']
            ])}${inputField('initialDeposit', 'موجودی اولیه (تومان)', 'number', 'مثلاً 1000000', 0)}`,
            payload: data => ({ type: Number(data.get('type')), initialDeposit: Number(data.get('initialDeposit') || 0) })
        },
        deposit: {
            title: 'واریز به حساب', endpoint: '/api/accounts/deposit', hint: 'مبلغ بلافاصله به موجودی افزوده می‌شود.',
            fields: id => accountSelect('accountId', 'حساب مقصد', null, id) + inputField('amount', 'مبلغ واریز (تومان)', 'number', 'مبلغ'),
            payload: data => ({ accountId: data.get('accountId'), amount: Number(data.get('amount')) })
        },
        withdraw: {
            title: 'برداشت از حساب', endpoint: '/api/accounts/withdraw', hint: 'برداشت بیشتر از موجودی امکان‌پذیر نیست.',
            fields: id => accountSelect('accountId', 'حساب مبدأ', null, id) + inputField('amount', 'مبلغ برداشت (تومان)', 'number', 'مبلغ'),
            payload: data => ({ accountId: data.get('accountId'), amount: Number(data.get('amount')) })
        },
        transfer: {
            title: 'انتقال حساب به حساب', endpoint: '/api/accounts/transfer', hint: 'شماره حساب مقصد باید 14 رقم باشد.',
            fields: id => accountSelect('accountId', 'حساب مبدأ', null, id) + inputField('destinationAccountNumber', 'شماره حساب مقصد', 'text', '14 رقم', null, null, 14) + inputField('amount', 'مبلغ انتقال (تومان)', 'number', 'مبلغ'),
            payload: data => ({ accountId: data.get('accountId'), destinationAccountNumber: digitsOnly(data.get('destinationAccountNumber')), amount: Number(data.get('amount')) })
        },
        'card-transfer': {
            title: 'کارت‌به‌کارت', endpoint: '/api/accounts/card-transfer', hint: 'فقط کارت‌های متعلق به شما در فهرست مبدأ نمایش داده می‌شوند.',
            fields: () => cardSelect() + inputField('destinationCardNumber', 'شماره کارت مقصد', 'text', '16 رقم', null, null, 16) + inputField('amount', 'مبلغ انتقال (تومان)', 'number', 'مبلغ'),
            payload: data => ({ sourceCardNumber: data.get('sourceCardNumber'), destinationCardNumber: digitsOnly(data.get('destinationCardNumber')), amount: Number(data.get('amount')) })
        },
        'cheque-book': {
            title: 'درخواست دسته‌چک', endpoint: '/api/cheques/book', hint: 'حداکثر 10 برگه استفاده‌نشده می‌توانید داشته باشید.',
            fields: () => accountSelect('accountId', 'حساب جاری', 1) + inputField('count', 'تعداد برگه', 'number', '1 تا 10', 1, 10),
            payload: data => ({ accountId: data.get('accountId'), count: Number(data.get('count')) })
        },
        'write-cheque': {
            title: 'صدور چک', endpoint: '/api/cheques/write', hint: 'اولین برگه آماده دسته‌چک برای این عملیات استفاده می‌شود.',
            fields: () => accountSelect('accountId', 'حساب جاری', 1) + inputField('recipientAccountNumber', 'شماره حساب گیرنده', 'text', '14 رقم', null, null, 14) + inputField('amount', 'مبلغ چک (تومان)', 'number', 'مبلغ'),
            payload: data => ({ accountId: data.get('accountId'), recipientAccountNumber: digitsOnly(data.get('recipientAccountNumber')), amount: Number(data.get('amount')) })
        },
        loan: {
            title: 'درخواست وام', endpoint: '/api/loans', hint: 'وام فقط به حساب قرض‌الحسنه و در 3 تا 36 قسط پرداخت می‌شود.',
            fields: () => accountSelect('accountId', 'حساب قرض‌الحسنه', 2) + inputField('amount', 'مبلغ وام (تومان)', 'number', 'مبلغ') + inputField('installmentCount', 'تعداد اقساط', 'number', '3 تا 36', 3, 36),
            payload: data => ({ accountId: data.get('accountId'), amount: Number(data.get('amount')), installmentCount: Number(data.get('installmentCount')) })
        }
    };

    function openAction(name, accountId) {
        const definition = actionDefinitions[name];
        if (!definition || !state.dashboard || !modalTitle || !modalFields || !modalHint) return;
        state.action = name;
        modalTitle.textContent = definition.title;
        modalFields.innerHTML = definition.fields(accountId);
        modalHint.textContent = definition.hint;

        root.querySelectorAll('.service-action-switch [data-open-action]').forEach(button => {
            button.classList.toggle('active', button.dataset.openAction === name);
        });

        if (modal) {
            modal.hidden = false;
            document.body.style.overflow = 'hidden';
        }

        modalFields.querySelector('input,select')?.focus();
    }

    function closeModal() {
        if (modal) modal.hidden = true;
        document.body.style.overflow = '';
        state.action = null;
        actionForm?.reset();
    }

    function accountSelect(name, label, type, selectedId) {
        const accounts = (state.dashboard?.accounts || []).filter(item => !type || item.type === type);
        const options = accounts.length
            ? accounts.map(item => `<option value="${item.id}" ${selectedId === item.id ? 'selected' : ''}>${escapeHtml(item.typeTitle)} · ${escapeHtml(item.accountNumber)}</option>`).join('')
            : '<option value="">حساب واجد شرایط وجود ندارد</option>';
        return `<div><label for="field-${name}">${label}</label><select id="field-${name}" name="${name}" required>${options}</select></div>`;
    }

    function cardSelect() {
        const cards = (state.dashboard?.accounts || []).filter(item => item.card);
        const options = cards.length
            ? cards.map(item => `<option value="${item.card.cardNumber}">${escapeHtml(item.typeTitle)} · •••• ${escapeHtml(item.card.cardNumber.slice(-4))}</option>`).join('')
            : '<option value="">کارت فعالی وجود ندارد</option>';
        return `<div><label for="field-source-card">کارت مبدأ</label><select id="field-source-card" name="sourceCardNumber" required>${options}</select></div>`;
    }

    function selectField(name, label, options) {
        return `<div><label for="field-${name}">${label}</label><select id="field-${name}" name="${name}" required>${options.map(item => `<option value="${item[0]}">${item[1]}</option>`).join('')}</select></div>`;
    }

    function inputField(name, label, type, placeholder, min = 1, max = null, maxLength = null) {
        const mode = type === 'number' ? 'numeric' : 'text';
        return `<div><label for="field-${name}">${label}</label><input id="field-${name}" name="${name}" type="${type}" inputmode="${mode}" placeholder="${placeholder}" ${min !== null ? `min="${min}"` : ''} ${max !== null ? `max="${max}"` : ''} ${maxLength !== null ? `maxlength="${maxLength}"` : ''} required /></div>`;
    }

    actionForm?.addEventListener('submit', async event => {
        event.preventDefault();
        const definition = actionDefinitions[state.action];
        if (!definition || !submitButton) return;
        submitButton.disabled = true;
        submitButton.textContent = t('در حال پردازش...');

        try {
            const data = new FormData(actionForm);
            const response = await post(definition.endpoint, definition.payload(data));
            const completedAction = state.action;
            if (!inlineMode) closeModal();
            await loadDashboard(response.message);
            if (inlineMode && completedAction) openAction(completedAction);
        } catch (error) {
            toast(error.message, true);
        } finally {
            submitButton.disabled = false;
            submitButton.textContent = t('تأیید و ادامه');
        }
    });

    document.addEventListener('click', async event => {
        const actionButton = event.target.closest('[data-open-action]');
        if (actionButton) openAction(actionButton.dataset.openAction, actionButton.dataset.accountId);

        const issueButton = event.target.closest('[data-issue-card]');
        if (issueButton) await runQuickAction('/api/accounts/card', { accountId: issueButton.dataset.issueCard });

        const loanButton = event.target.closest('[data-pay-loan]');
        if (loanButton && confirm(t('قسط این وام از موجودی حساب کسر شود؟'))) {
            await runQuickAction('/api/loans/pay', { loanId: loanButton.dataset.payLoan });
        }

        const chequeButton = event.target.closest('[data-clear-cheque]');
        if (chequeButton && confirm(t('آیا از پاس‌کردن این چک مطمئن هستید؟'))) {
            await runQuickAction('/api/cheques/clear', { chequeId: chequeButton.dataset.clearCheque });
        }

        const scrollButton = event.target.closest('[data-scroll-target]');
        if (scrollButton) document.getElementById(scrollButton.dataset.scrollTarget)?.scrollIntoView();

        const accountCard = event.target.closest('[data-account-details]');
        const interactiveTarget = event.target.closest('button,a,input,select,textarea');
        if (accountCard && !interactiveTarget) {
            window.location.assign(accountCard.dataset.accountDetails);
        }
    });

    async function runQuickAction(url, body) {
        try {
            const response = await post(url, body);
            await loadDashboard(response.message);
        } catch (error) {
            toast(error.message, true);
        }
    }

    document.querySelector('[data-modal-close]')?.addEventListener('click', closeModal);
    modal?.addEventListener('click', event => { if (event.target === modal) closeModal(); });
    document.addEventListener('keydown', event => {
        if (event.key === 'Escape' && modal && !modal.hidden) closeModal();

        const accountCard = event.target.closest?.('[data-account-details]');
        const keyboardInteractive = event.target.closest?.('button,a,input,select,textarea');
        if (accountCard && !keyboardInteractive && (event.key === 'Enter' || event.key === ' ')) {
            event.preventDefault();
            window.location.assign(accountCard.dataset.accountDetails);
        }
    });

    function setText(selector, value) {
        const element = document.querySelector(selector);
        if (element) element.textContent = value;
    }

    document.addEventListener('mybank:languagechange', () => {
        if (state.dashboard) render();
    });

    function toast(message, error = false) {
        const stack = document.querySelector('[data-toast-stack]');
        if (!stack) return;
        const item = document.createElement('div');
        item.className = `toast${error ? ' error' : ''}`;
        item.innerHTML = `<b>${error ? '!' : '✓'}</b><span>${escapeHtml(message)}</span>`;
        stack.appendChild(item);
        setTimeout(() => item.remove(), 4200);
    }

    async function initializeDashboard() {
        await loadDashboard();

        const query = new URLSearchParams(window.location.search);
        const requestedAction = query.get('action');
        const initialAction = requestedAction || root.dataset.initialAction;
        const selectedAccountId = query.get('accountId');

        if (initialAction && actionDefinitions[initialAction]) {
            openAction(initialAction, selectedAccountId);
            if (requestedAction) {
                window.history.replaceState({}, '', `${window.location.pathname}${window.location.hash}`);
            }
        }
    }

    initializeDashboard();
})();
