// ==========================================================================
// SwapIt Front-end Interactions & Utilities (CSP Compliant)
// ==========================================================================

document.addEventListener('DOMContentLoaded', function () {

    // 1. Image Fallback Handling (Capturing Event - Replaces all inline onerror attributes)
    const placeholderUrl = '/images/placeholder.svg';
    document.addEventListener('error', function (e) {
        if (e.target && e.target.tagName && e.target.tagName.toLowerCase() === 'img') {
            if (!e.target.dataset.triedFallback) {
                e.target.dataset.triedFallback = 'true';
                e.target.src = placeholderUrl;
            }
        }
    }, true);

    // Initial check for images that failed before script loaded
    document.querySelectorAll('img').forEach(function (img) {
        if (img.complete && img.naturalHeight === 0) {
            img.src = placeholderUrl;
        }
    });

    // 2. Navigation History Back Actions (Replaces javascript:history.back() URLs)
    document.addEventListener('click', function (e) {
        const backBtn = e.target.closest('[data-action="history-back"]');
        if (backBtn) {
            e.preventDefault();
            window.history.back();
        }
    });

    // 3. Form Submit-Button Loading State
    document.querySelectorAll('form').forEach(function (form) {
        form.addEventListener('submit', function (e) {
            if (e.defaultPrevented || (window.jQuery && typeof window.jQuery.fn.valid === 'function' && !window.jQuery(form).valid())) {
                return;
            }

            const submitBtn = e.submitter || form.querySelector('button[type="submit"]');
            if (submitBtn && submitBtn.tagName === 'BUTTON' && !submitBtn.disabled && !submitBtn.classList.contains('no-loading')) {
                submitBtn.dataset.originalContent = submitBtn.innerHTML;
                const spinner = '<span class="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true"></span>';
                submitBtn.innerHTML = spinner + (submitBtn.dataset.loadingText || 'Please wait...');
                submitBtn.classList.add('disabled');
            }
        });
    });

    // 3b. Show / hide password toggle (eye icon) on every password field inside an input-group
    document.querySelectorAll('.input-group input[type="password"]').forEach(function (input) {
        const group = input.closest('.input-group');
        if (!group || group.querySelector('.password-toggle')) return;

        const btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'btn btn-outline-secondary password-toggle no-loading';
        btn.setAttribute('aria-label', 'Show password');
        btn.setAttribute('title', 'Show password');
        btn.innerHTML = '<i class="bi bi-eye"></i>';

        btn.addEventListener('click', function () {
            const show = input.type === 'password';
            input.type = show ? 'text' : 'password';
            btn.innerHTML = show ? '<i class="bi bi-eye-slash"></i>' : '<i class="bi bi-eye"></i>';
            btn.setAttribute('aria-label', show ? 'Hide password' : 'Show password');
            btn.setAttribute('title', show ? 'Hide password' : 'Show password');
            input.focus();
        });

        group.appendChild(btn);
    });

    // 3c. Favorite hearts: toggle in place (AJAX) instead of navigating to the Favorites page
    function showFavoriteNotice(message) {
        const el = document.createElement('div');
        el.className = 'alert alert-danger shadow position-fixed bottom-0 end-0 m-3 small';
        el.setAttribute('role', 'alert');
        el.style.zIndex = '2000';
        el.textContent = message;
        document.body.appendChild(el);
        setTimeout(function () { el.remove(); }, 3500);
    }

    function setFavoriteState(btn, isFavorited) {
        btn.classList.toggle('active', !!isFavorited);
        btn.setAttribute('title', isFavorited ? 'Remove from favorites' : 'Save to favorites');
        const icon = btn.querySelector('i.bi');
        if (icon) {
            icon.classList.remove('bi-heart', 'bi-heart-fill');
            icon.classList.add(isFavorited ? 'bi-heart-fill' : 'bi-heart');
        }
    }

    document.addEventListener('submit', async function (e) {
        const form = e.target instanceof Element ? e.target.closest('form[data-favorite-form]') : null;
        if (!form) return;
        e.preventDefault();

        const btn = form.querySelector('button[type="submit"]');
        if (!btn || btn.dataset.busy === '1') return;
        btn.dataset.busy = '1';

        try {
            const resp = await fetch(form.action, {
                method: 'POST',
                body: new FormData(form),
                headers: { 'X-Requested-With': 'XMLHttpRequest' },
                credentials: 'same-origin'
            });

            // Session expired: the server redirected us to the login page
            if (resp.redirected && /\/Account\/Login/i.test(resp.url)) {
                window.location.href = resp.url;
                return;
            }

            const data = await resp.json();
            if (data.success) {
                setFavoriteState(btn, data.isFavorited);

                // On the Favorites page an un-favorited item disappears right away
                const item = btn.closest('[data-favorites-item]');
                if (item && !data.isFavorited) {
                    item.style.transition = 'opacity 0.25s ease, transform 0.25s ease';
                    item.style.opacity = '0';
                    item.style.transform = 'scale(0.95)';
                    setTimeout(function () {
                        const row = item.parentElement;
                        item.remove();
                        if (row && row.querySelectorAll('[data-favorites-item]').length === 0) {
                            window.location.reload(); // shows the empty state
                        }
                    }, 250);
                }
            } else {
                showFavoriteNotice(data.message || 'Could not update your favorites. Please try again.');
            }
        } catch (err) {
            showFavoriteNotice('Could not update your favorites. Please try again.');
        } finally {
            btn.dataset.busy = '0';
        }
    });

    // 4. Reusable Confirm Modal Wiring
    const confirmModalEl = document.getElementById('confirmModal');
    if (confirmModalEl) {
        confirmModalEl.addEventListener('show.bs.modal', function (event) {
            const button = event.relatedTarget;
            if (!button) return;

            const title = button.getAttribute('data-confirm-title') || 'Confirm Action';
            const message = button.getAttribute('data-confirm-message') || 'Are you sure you want to proceed?';
            const action = button.getAttribute('data-confirm-action') || '';
            const btnText = button.getAttribute('data-confirm-btn-text') || 'Confirm';
            const btnClass = button.getAttribute('data-confirm-btn-class') || 'btn-danger';

            const modalTitle = confirmModalEl.querySelector('.modal-title');
            const modalBody = confirmModalEl.querySelector('.modal-body-message');
            const modalForm = confirmModalEl.querySelector('#confirmModalForm');
            const confirmBtn = confirmModalEl.querySelector('#confirmModalSubmitBtn');

            if (modalTitle) modalTitle.textContent = title;
            if (modalBody) modalBody.textContent = message;
            if (modalForm && action) modalForm.setAttribute('action', action);
            if (confirmBtn) {
                confirmBtn.textContent = btnText;
                confirmBtn.className = 'btn ' + btnClass;
            }
        });
    }

    // 5. Listing Details Gallery Thumbnail Switcher
    const mainGalleryImage = document.getElementById('mainGalleryImage');
    const thumbnails = document.querySelectorAll('.thumb-item');
    if (mainGalleryImage && thumbnails.length > 0) {
        thumbnails.forEach(function (thumb) {
            thumb.addEventListener('click', function () {
                const targetSrc = this.getAttribute('data-full-src');
                if (targetSrc) {
                    mainGalleryImage.src = targetSrc;
                    thumbnails.forEach(t => t.classList.remove('active'));
                    this.classList.add('active');
                }
            });
        });
    }

    // 6. Avatar Upload File Preview
    const avatarInput = document.getElementById('avatarFileInput');
    const avatarPreview = document.getElementById('avatarPreviewImage');
    if (avatarInput && avatarPreview) {
        avatarInput.addEventListener('change', function () {
            const file = this.files[0];
            if (file) {
                const reader = new FileReader();
                reader.onload = function (e) {
                    avatarPreview.src = e.target.result;
                };
                reader.readAsDataURL(file);
            }
        });
    }

    // 7. Interactive Star Rating Widget (Reviews/Create)
    const starWidget = document.getElementById('starRatingWidget');
    const ratingInput = document.getElementById('ratingInput');
    const ratingLabel = document.getElementById('ratingLabel');
    if (starWidget && ratingInput) {
        const starButtons = starWidget.querySelectorAll('.star-btn');
        const labels = {
            1: '1 - Terrible',
            2: '2 - Poor',
            3: '3 - Average',
            4: '4 - Very Good',
            5: '5 - Excellent'
        };

        function updateStars(val) {
            starButtons.forEach(function (btn) {
                const btnVal = parseInt(btn.getAttribute('data-value'), 10);
                const icon = btn.querySelector('i');
                if (icon) {
                    if (btnVal <= val) {
                        icon.classList.remove('bi-star');
                        icon.classList.add('bi-star-fill');
                    } else {
                        icon.classList.remove('bi-star-fill');
                        icon.classList.add('bi-star');
                    }
                }
            });
            if (ratingLabel && labels[val]) {
                ratingLabel.textContent = labels[val];
            }
        }

        starButtons.forEach(function (btn) {
            btn.addEventListener('click', function () {
                const val = parseInt(this.getAttribute('data-value'), 10);
                ratingInput.value = val;
                updateStars(val);
            });
        });

        // Initialize display
        const initVal = parseInt(ratingInput.value, 10) || 5;
        updateStars(initVal);
    }

    // 8. Textarea Character Counters
    function setupCharCounter(textareaId, counterId, maxLen) {
        const textarea = document.getElementById(textareaId);
        const counter = document.getElementById(counterId);
        if (textarea && counter) {
            const updateCount = function () {
                counter.textContent = textarea.value.length + '/' + maxLen;
            };
            textarea.addEventListener('input', updateCount);
            updateCount();
        }
    }

    setupCharCounter('Description', 'reportCharCounter', 1000);
    setupCharCounter('Comment', 'reviewCharCounter', 1000);
    setupCharCounter('Message', 'charCounter', 500);

    // 9. Swap Proposal Selectable Item Cards & Live Exchange Review (Swaps/Propose)
    const proposalRadios = document.querySelectorAll('.item-radio');
    const reviewOfferedTitle = document.getElementById('reviewOfferedTitle');
    const reviewOfferedCondition = document.getElementById('reviewOfferedCondition');
    const reviewOfferedImage = document.getElementById('reviewOfferedImage');
    const cashTopUpInput = document.getElementById('cashTopUpInput');
    const reviewCashTopUp = document.getElementById('reviewCashTopUp');

    function updateSwapReviewSelection(radio) {
        if (!radio || !radio.checked) return;
        if (reviewOfferedTitle) reviewOfferedTitle.textContent = radio.dataset.itemTitle || 'Selected item';
        if (reviewOfferedCondition) reviewOfferedCondition.textContent = radio.dataset.itemCondition || '';
        if (reviewOfferedImage && radio.dataset.itemImage) reviewOfferedImage.src = radio.dataset.itemImage;
    }

    if (proposalRadios.length > 0) {
        proposalRadios.forEach(function (radio) {
            if (radio.checked) {
                updateSwapReviewSelection(radio);
            }
            radio.addEventListener('change', function () {
                document.querySelectorAll('.selectable-card').forEach(function (card) {
                    card.classList.remove('border-teal', 'shadow-xs', 'bg-teal-subtle');
                    card.classList.add('border');
                });
                if (this.checked) {
                    const parentCard = this.closest('.selectable-card');
                    if (parentCard) {
                        parentCard.classList.remove('border');
                        parentCard.classList.add('border-teal', 'shadow-xs', 'bg-teal-subtle');
                    }
                    updateSwapReviewSelection(this);
                }
            });
        });
    }

    const proposeDiffRadios = document.querySelectorAll('.propose-diff-radio');
    const proposeCashTopUpGroup = document.getElementById('proposeCashTopUpGroup');

    function updateProposeCashReview() {
        const selectedDiff = document.querySelector('.propose-diff-radio:checked');
        const dir = selectedDiff ? selectedDiff.value : 'OwnerReceives';
        const isNone = dir === 'None' || dir === '0';
        const isOwnerPays = dir === 'OwnerPays' || dir === '1';

        if (proposeCashTopUpGroup) {
            proposeCashTopUpGroup.style.display = isNone ? 'none' : 'block';
        }
        if (cashTopUpInput) {
            if (isNone) {
                cashTopUpInput.value = '0';
                cashTopUpInput.removeAttribute('min');
            } else {
                cashTopUpInput.setAttribute('min', '0.01');
            }
        }

        if (reviewCashTopUp) {
            const ownerName = reviewCashTopUp.dataset.ownerName || 'Owner';
            const val = cashTopUpInput ? parseFloat(cashTopUpInput.value) : 0;
            const safeVal = isNaN(val) || val < 0 ? 0 : val;
            const formatted = 'EGP ' + safeVal.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

            if (isNone || safeVal <= 0) {
                reviewCashTopUp.textContent = 'EGP 0.00 (No price difference)';
            } else if (isOwnerPays) {
                reviewCashTopUp.textContent = ownerName + ' pays you ' + formatted;
            } else {
                reviewCashTopUp.textContent = 'You pay ' + ownerName + ' ' + formatted;
            }
        }
    }

    if (cashTopUpInput || proposeDiffRadios.length > 0) {
        proposeDiffRadios.forEach(function (radio) {
            radio.addEventListener('change', function () {
                if (cashTopUpInput && this.value !== 'None' && (cashTopUpInput.value === '0' || cashTopUpInput.value === '0.00')) {
                    cashTopUpInput.value = '';
                }
                updateProposeCashReview();
            });
        });
        if (cashTopUpInput) {
            cashTopUpInput.addEventListener('input', updateProposeCashReview);
        }
        updateProposeCashReview();
    }

    // 10. Swap Confirmation & Workspace Address Radio Cards (Event Delegation)
    document.addEventListener('change', function (e) {
        if (e.target && e.target.classList && e.target.classList.contains('address-radio')) {
            document.querySelectorAll('.address-card').forEach(function (card) {
                card.classList.remove('border-teal', 'bg-teal-subtle', 'shadow-xs');
            });
            if (e.target.checked) {
                const parentCard = e.target.closest('.address-card');
                if (parentCard) {
                    parentCard.classList.add('border-teal', 'bg-teal-subtle', 'shadow-xs');
                }
            }
        }
    });

    // 10b. Unified Swap Workspace: Inline Address, Inline Wallet Top-Up & Live Polling
    const swapRoot = document.getElementById('swapWorkspaceRoot');
    if (swapRoot) {
        const payAndConfirmBtn = document.getElementById('payAndConfirmBtn');
        const confirmForm = document.getElementById('swapWorkspaceConfirmForm');
        const getAntiForgeryToken = function () {
            const inp = document.querySelector('input[name="__RequestVerificationToken"]');
            return inp ? inp.value : '';
        };

        let walletHasSufficient = !document.getElementById('swapShortfallBox') ||
            document.getElementById('swapShortfallBox').classList.contains('d-none');

        const refreshConfirmButtonState = function () {
            if (!payAndConfirmBtn) return;
            const hasSelectedAddr = !!document.querySelector('input[name="SelectedAddressId"]:checked');
            payAndConfirmBtn.disabled = !(walletHasSufficient && hasSelectedAddr);
        };

        // Inline Add Address
        const toggleAddrBtn = document.getElementById('toggleInlineAddressBtn');
        const cancelAddrBtn = document.getElementById('cancelInlineAddressBtn');
        const addrPanel = document.getElementById('inlineAddressPanel');
        const saveAddrBtn = document.getElementById('saveInlineAddressBtn');
        const addrError = document.getElementById('inlineAddressError');
        const savedAddressesList = document.getElementById('savedAddressesList');

        if (toggleAddrBtn && addrPanel) {
            toggleAddrBtn.addEventListener('click', function () {
                addrPanel.classList.toggle('d-none');
                if (addrError) addrError.classList.add('d-none');
            });
        }
        if (cancelAddrBtn && addrPanel) {
            cancelAddrBtn.addEventListener('click', function () {
                addrPanel.classList.add('d-none');
            });
        }

        if (saveAddrBtn && addrPanel && savedAddressesList) {
            saveAddrBtn.addEventListener('click', async function () {
                if (saveAddrBtn.disabled) return;
                saveAddrBtn.disabled = true;
                if (addrError) addrError.classList.add('d-none');

                const fd = new FormData();
                fd.append('__RequestVerificationToken', getAntiForgeryToken());
                fd.append('Label', document.getElementById('inlineAddrLabel')?.value || '');
                fd.append('Governorate', document.getElementById('inlineAddrGov')?.value || '');
                fd.append('City', document.getElementById('inlineAddrCity')?.value || '');
                fd.append('Street', document.getElementById('inlineAddrStreet')?.value || '');
                fd.append('PhoneNumber', document.getElementById('inlineAddrPhone')?.value || '');
                fd.append('IsDefault', document.getElementById('inlineAddrDefault')?.checked ? 'true' : 'false');

                try {
                    const resp = await fetch(addrPanel.dataset.submitUrl, {
                        method: 'POST',
                        body: fd,
                        headers: { 'X-Requested-With': 'XMLHttpRequest' },
                        credentials: 'same-origin'
                    });
                    const data = await resp.json();
                    if (!data.success) {
                        if (addrError) {
                            addrError.textContent = data.message || 'Please check the address fields.';
                            addrError.classList.remove('d-none');
                        }
                        return;
                    }

                    const noAddr = document.getElementById('noAddressesNotice');
                    if (noAddr) noAddr.remove();

                    document.querySelectorAll('.address-card').forEach(function (card) {
                        card.classList.remove('border-teal', 'bg-teal-subtle', 'shadow-xs');
                    });

                    const a = data.address;
                    const col = document.createElement('div');
                    col.className = 'col';

                    const labelEl = document.createElement('label');
                    labelEl.className = 'card rounded-3 p-3 border cursor-pointer address-card border-teal bg-teal-subtle shadow-xs';
                    labelEl.style.cursor = 'pointer';

                    const rowDiv = document.createElement('div');
                    rowDiv.className = 'd-flex align-items-start gap-3';

                    const radio = document.createElement('input');
                    radio.type = 'radio';
                    radio.name = 'SelectedAddressId';
                    radio.value = a.id;
                    radio.checked = true;
                    radio.className = 'form-check-input address-radio mt-1';

                    const bodyDiv = document.createElement('div');
                    bodyDiv.className = 'flex-grow-1 small';

                    const titleDiv = document.createElement('div');
                    titleDiv.className = 'd-flex align-items-center gap-2';
                    const nameSpan = document.createElement('span');
                    nameSpan.className = 'fw-bold text-dark';
                    nameSpan.textContent = a.label;
                    titleDiv.appendChild(nameSpan);
                    if (a.isDefault) {
                        const defBadge = document.createElement('span');
                        defBadge.className = 'badge bg-teal-subtle text-teal';
                        defBadge.textContent = 'Default';
                        titleDiv.appendChild(defBadge);
                    }

                    const detailDiv = document.createElement('div');
                    detailDiv.className = 'text-muted';
                    detailDiv.textContent = `${a.street}, ${a.city}, ${a.governorate} • ${a.phoneNumber}`;

                    bodyDiv.appendChild(titleDiv);
                    bodyDiv.appendChild(detailDiv);
                    rowDiv.appendChild(radio);
                    rowDiv.appendChild(bodyDiv);
                    labelEl.appendChild(rowDiv);
                    col.appendChild(labelEl);
                    savedAddressesList.appendChild(col);

                    addrPanel.classList.add('d-none');
                    refreshConfirmButtonState();
                } catch (err) {
                    if (addrError) {
                        addrError.textContent = 'Could not save address right now. Please try again.';
                        addrError.classList.remove('d-none');
                    }
                } finally {
                    saveAddrBtn.disabled = false;
                }
            });
        }

        // Inline Wallet Top-Up
        const toggleTopUpBtn = document.getElementById('toggleInlineTopUpBtn');
        const closeTopUpBtn = document.getElementById('closeInlineTopUpBtn');
        const topUpPanel = document.getElementById('swapTopUpPanel');
        const submitTopUpBtn = document.getElementById('submitInlineTopUpBtn');
        const topUpError = document.getElementById('inlineTopUpError');
        const topUpSuccessBanner = document.getElementById('inlineTopUpSuccessBanner');
        const walletBalanceDisplay = document.getElementById('swapWalletBalanceDisplay');
        const shortfallBox = document.getElementById('swapShortfallBox');
        const shortfallAmountEl = document.getElementById('swapShortfallAmount');
        const idempKeyInput = document.getElementById('inlineTopUpIdempotencyKey');

        if (toggleTopUpBtn && topUpPanel) {
            toggleTopUpBtn.addEventListener('click', function () {
                topUpPanel.classList.toggle('d-none');
                if (topUpError) topUpError.classList.add('d-none');
            });
        }
        if (closeTopUpBtn && topUpPanel) {
            closeTopUpBtn.addEventListener('click', function () {
                topUpPanel.classList.add('d-none');
            });
        }

        if (submitTopUpBtn && topUpPanel) {
            submitTopUpBtn.addEventListener('click', async function () {
                if (submitTopUpBtn.disabled) return;
                submitTopUpBtn.disabled = true;
                if (topUpError) topUpError.classList.add('d-none');

                const fd = new FormData();
                fd.append('__RequestVerificationToken', getAntiForgeryToken());
                fd.append('orderId', swapRoot.dataset.orderId || '');
                fd.append('testCardId', document.getElementById('inlineTopUpCard')?.value || '');
                fd.append('amount', document.getElementById('inlineTopUpAmount')?.value || '0');
                fd.append('idempotencyKey', idempKeyInput ? idempKeyInput.value : '');

                try {
                    const resp = await fetch(topUpPanel.dataset.submitUrl, {
                        method: 'POST',
                        body: fd,
                        headers: { 'X-Requested-With': 'XMLHttpRequest' },
                        credentials: 'same-origin'
                    });
                    const data = await resp.json();
                    if (!data.success) {
                        if (topUpError) {
                            topUpError.textContent = data.message || 'Top-up failed. Please check the selected test card or amount.';
                            topUpError.classList.remove('d-none');
                        }
                        if (idempKeyInput && window.crypto && typeof window.crypto.randomUUID === 'function') {
                            idempKeyInput.value = window.crypto.randomUUID().replace(/-/g, '');
                        }
                        return;
                    }

                    const fmt = function (v) {
                        return 'EGP ' + Number(v).toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
                    };

                    if (walletBalanceDisplay) {
                        walletBalanceDisplay.textContent = fmt(data.newBalance);
                        walletBalanceDisplay.classList.remove('text-danger', 'text-success');
                        walletBalanceDisplay.classList.add(data.hasSufficientFunds ? 'text-success' : 'text-danger');
                    }

                    walletHasSufficient = !!data.hasSufficientFunds;

                    if (data.hasSufficientFunds) {
                        if (shortfallBox) shortfallBox.classList.add('d-none');
                        topUpPanel.classList.add('d-none');
                    } else {
                        if (shortfallAmountEl) shortfallAmountEl.textContent = fmt(data.shortfall);
                        const amtInput = document.getElementById('inlineTopUpAmount');
                        if (amtInput) amtInput.value = Number(data.shortfall).toFixed(2);
                    }

                    if (topUpSuccessBanner) {
                        topUpSuccessBanner.textContent = data.message;
                        topUpSuccessBanner.classList.remove('d-none');
                    }

                    if (idempKeyInput && window.crypto && typeof window.crypto.randomUUID === 'function') {
                        idempKeyInput.value = window.crypto.randomUUID().replace(/-/g, '');
                    }

                    refreshConfirmButtonState();
                } catch (err) {
                    if (topUpError) {
                        topUpError.textContent = 'Could not reach server for top-up. Please try again.';
                        topUpError.classList.remove('d-none');
                    }
                } finally {
                    submitTopUpBtn.disabled = false;
                }
            });
        }

        // Prevent double-submit on Pay with Wallet & Confirm
        if (confirmForm && payAndConfirmBtn) {
            confirmForm.addEventListener('submit', function () {
                if (payAndConfirmBtn.dataset.submitting === '1') {
                    return false;
                }
                payAndConfirmBtn.dataset.submitting = '1';
            });
        }

        // Lightweight automatic status polling so participant transitions without manual refresh
        if (swapRoot.dataset.shouldPoll === 'true' && swapRoot.dataset.pollUrl) {
            const initialStage = swapRoot.dataset.stage;
            const initialOrderId = swapRoot.dataset.orderId || '';
            const initialOtherConfirmed = swapRoot.dataset.otherConfirmed === 'true';
            const initialOtherReceipt = swapRoot.dataset.otherReceipt === 'true';
            const dealBaseUrl = swapRoot.dataset.dealBaseUrl || '/Swaps/Deal';

            const pollTimer = setInterval(async function () {
                if (document.hidden || document.querySelector('.modal.show')) return;
                const editingInline = (addrPanel && !addrPanel.classList.contains('d-none')) ||
                    (topUpPanel && !topUpPanel.classList.contains('d-none'));
                if (editingInline) return;

                try {
                    const resp = await fetch(swapRoot.dataset.pollUrl, {
                        headers: { 'X-Requested-With': 'XMLHttpRequest' },
                        credentials: 'same-origin'
                    });
                    if (!resp.ok) return;
                    const state = await resp.json();

                    if (!initialOrderId && state.orderId) {
                        clearInterval(pollTimer);
                        window.location.href = `${dealBaseUrl}?orderId=${encodeURIComponent(state.orderId)}`;
                        return;
                    }

                    if (state.stage !== initialStage ||
                        !!state.otherPartyConfirmed !== initialOtherConfirmed ||
                        !!state.otherReceiptConfirmed !== initialOtherReceipt) {
                        clearInterval(pollTimer);
                        window.location.reload();
                    }
                } catch (e) {
                    // Ignore transient network poll errors
                }
            }, 3500);
        }
    }

    // 11. Wallet Withdrawal Remaining Balance Preview (Wallet/Withdraw)
    const withdrawBalanceEl = document.getElementById('withdrawAvailableBalance');
    const withdrawAmountInput = document.getElementById('withdrawAmountInput');
    const withdrawPreviewAmount = document.getElementById('withdrawPreviewAmount');
    const withdrawRemainingAmount = document.getElementById('withdrawRemainingAmount');
    const withdrawInsufficientWarning = document.getElementById('withdrawInsufficientWarning');

    if (withdrawBalanceEl && withdrawAmountInput && withdrawRemainingAmount) {
        const available = parseFloat(withdrawBalanceEl.dataset.balance || '0') || 0;
        const formatEgp = function (val) {
            return 'EGP ' + val.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
        };

        const updateWithdrawPreview = function () {
            const raw = parseFloat(withdrawAmountInput.value);
            const amount = isNaN(raw) || raw < 0 ? 0 : raw;
            const remaining = available - amount;

            if (withdrawPreviewAmount) {
                withdrawPreviewAmount.textContent = '-' + formatEgp(amount);
            }
            withdrawRemainingAmount.textContent = formatEgp(Math.max(0, remaining));

            if (withdrawInsufficientWarning) {
                if (amount > available) {
                    withdrawInsufficientWarning.classList.remove('d-none');
                    withdrawRemainingAmount.classList.add('text-danger');
                    withdrawRemainingAmount.classList.remove('text-teal');
                } else {
                    withdrawInsufficientWarning.classList.add('d-none');
                    withdrawRemainingAmount.classList.remove('text-danger');
                    withdrawRemainingAmount.classList.add('text-teal');
                }
            }
        };

        withdrawAmountInput.addEventListener('input', updateWithdrawPreview);
        updateWithdrawPreview();
    }

    // 12. Sale Checkout Inline Address + Inline Simulated Wallet Top-Up
    const saleCheckoutRoot = document.getElementById('saleCheckoutRoot');
    if (saleCheckoutRoot) {
        const salePayBtn = document.getElementById('salePayWithWalletBtn');
        const checkoutForm = document.getElementById('checkoutForm');
        const saleShortfallBox = document.getElementById('saleShortfallBox');
        const saleSufficientBox = document.getElementById('saleSufficientBox');
        const saleSavedList = document.getElementById('saleSavedAddressesList');
        const getSaleToken = function () {
            const inp = checkoutForm?.querySelector('input[name="__RequestVerificationToken"]') ||
                document.querySelector('input[name="__RequestVerificationToken"]');
            return inp ? inp.value : '';
        };

        let saleWalletSufficient = !saleShortfallBox || saleShortfallBox.classList.contains('d-none');

        const refreshSalePayButton = function () {
            if (!salePayBtn) return;
            const hasAddr = !!document.querySelector('input[name="SelectedAddressId"]:checked');
            salePayBtn.disabled = !(saleWalletSufficient && hasAddr);
        };

        document.addEventListener('change', function (e) {
            if (e.target && e.target.classList.contains('sale-address-radio')) {
                document.querySelectorAll('.sale-address-card').forEach(function (c) {
                    c.classList.remove('border-teal', 'bg-teal-subtle', 'shadow-xs');
                });
                const card = e.target.closest('.sale-address-card');
                if (card && e.target.checked) {
                    card.classList.add('border-teal', 'bg-teal-subtle', 'shadow-xs');
                }
                refreshSalePayButton();
            }
        });

        const saleToggleAddrBtn = document.getElementById('saleToggleInlineAddressBtn');
        const saleCancelAddrBtn = document.getElementById('saleCancelInlineAddressBtn');
        const saleAddrPanel = document.getElementById('saleInlineAddressPanel');
        const saleSaveAddrBtn = document.getElementById('saleSaveInlineAddressBtn');
        const saleAddrErr = document.getElementById('saleInlineAddressError');

        if (saleToggleAddrBtn && saleAddrPanel) {
            saleToggleAddrBtn.addEventListener('click', function () {
                saleAddrPanel.classList.toggle('d-none');
                if (saleAddrErr) saleAddrErr.classList.add('d-none');
            });
        }
        if (saleCancelAddrBtn && saleAddrPanel) {
            saleCancelAddrBtn.addEventListener('click', function () {
                saleAddrPanel.classList.add('d-none');
            });
        }

        if (saleSaveAddrBtn && saleAddrPanel && saleSavedList) {
            saleSaveAddrBtn.addEventListener('click', async function () {
                if (saleSaveAddrBtn.disabled) return;
                saleSaveAddrBtn.disabled = true;
                if (saleAddrErr) saleAddrErr.classList.add('d-none');

                const fd = new FormData();
                fd.append('__RequestVerificationToken', getSaleToken());
                fd.append('Label', document.getElementById('saleInlineAddrLabel')?.value || '');
                fd.append('Governorate', document.getElementById('saleInlineAddrGov')?.value || '');
                fd.append('City', document.getElementById('saleInlineAddrCity')?.value || '');
                fd.append('Street', document.getElementById('saleInlineAddrStreet')?.value || '');
                fd.append('PhoneNumber', document.getElementById('saleInlineAddrPhone')?.value || '');
                fd.append('IsDefault', document.getElementById('saleInlineAddrDefault')?.checked ? 'true' : 'false');

                try {
                    const resp = await fetch(saleAddrPanel.dataset.submitUrl, {
                        method: 'POST',
                        body: fd,
                        headers: { 'X-Requested-With': 'XMLHttpRequest' },
                        credentials: 'same-origin'
                    });
                    const data = await resp.json();
                    if (!data.success) {
                        if (saleAddrErr) {
                            saleAddrErr.textContent = data.message || 'Please check the address fields.';
                            saleAddrErr.classList.remove('d-none');
                        }
                        return;
                    }

                    const noNotice = document.getElementById('saleNoAddressesNotice');
                    if (noNotice) noNotice.remove();

                    document.querySelectorAll('.sale-address-card').forEach(function (card) {
                        card.classList.remove('border-teal', 'bg-teal-subtle', 'shadow-xs');
                    });

                    const a = data.address;
                    const labelEl = document.createElement('label');
                    labelEl.className = 'card p-3 rounded-3 border cursor-pointer sale-address-card border-teal bg-teal-subtle shadow-xs';
                    labelEl.style.cursor = 'pointer';

                    const rowDiv = document.createElement('div');
                    rowDiv.className = 'd-flex align-items-start gap-3';

                    const radio = document.createElement('input');
                    radio.type = 'radio';
                    radio.name = 'SelectedAddressId';
                    radio.value = a.id;
                    radio.checked = true;
                    radio.className = 'form-check-input sale-address-radio mt-1';

                    const bodyDiv = document.createElement('div');
                    bodyDiv.className = 'flex-grow-1';

                    const headerDiv = document.createElement('div');
                    headerDiv.className = 'd-flex justify-content-between align-items-center mb-1';
                    const nameSpan = document.createElement('span');
                    nameSpan.className = 'fw-bold text-dark';
                    nameSpan.textContent = a.label;
                    headerDiv.appendChild(nameSpan);
                    if (a.isDefault) {
                        const defBadge = document.createElement('span');
                        defBadge.className = 'badge bg-teal-subtle text-teal';
                        defBadge.textContent = 'Default';
                        headerDiv.appendChild(defBadge);
                    }

                    const line1 = document.createElement('div');
                    line1.className = 'small text-muted mb-1';
                    line1.textContent = `${a.street}, ${a.city}, ${a.governorate}`;

                    const line2 = document.createElement('div');
                    line2.className = 'small text-muted';
                    line2.textContent = a.phoneNumber;

                    bodyDiv.appendChild(headerDiv);
                    bodyDiv.appendChild(line1);
                    bodyDiv.appendChild(line2);
                    rowDiv.appendChild(radio);
                    rowDiv.appendChild(bodyDiv);
                    labelEl.appendChild(rowDiv);
                    saleSavedList.appendChild(labelEl);

                    saleAddrPanel.classList.add('d-none');
                    refreshSalePayButton();
                } catch (err) {
                    if (saleAddrErr) {
                        saleAddrErr.textContent = 'Could not save address right now. Please try again.';
                        saleAddrErr.classList.remove('d-none');
                    }
                } finally {
                    saleSaveAddrBtn.disabled = false;
                }
            });
        }

        const saleToggleTopUpBtn = document.getElementById('saleToggleInlineTopUpBtn');
        const saleCloseTopUpBtn = document.getElementById('saleCloseInlineTopUpBtn');
        const saleTopUpPanel = document.getElementById('saleTopUpPanel');
        const saleSubmitTopUpBtn = document.getElementById('saleSubmitInlineTopUpBtn');
        const saleTopUpErr = document.getElementById('saleInlineTopUpError');
        const saleTopUpBanner = document.getElementById('saleInlineTopUpSuccessBanner');
        const saleBalanceDisplay = document.getElementById('saleWalletBalanceDisplay');
        const saleSummaryBalanceDisplay = document.getElementById('saleSummaryBalanceDisplay');
        const saleShortfallAmt = document.getElementById('saleShortfallAmount');
        const saleSummaryShortfallRow = document.getElementById('saleSummaryShortfallRow');
        const saleSummaryShortfallAmt = document.getElementById('saleSummaryShortfallAmount');
        const saleIdempKeyInput = document.getElementById('saleInlineTopUpIdempotencyKey');

        if (saleToggleTopUpBtn && saleTopUpPanel) {
            saleToggleTopUpBtn.addEventListener('click', function () {
                saleTopUpPanel.classList.toggle('d-none');
                if (saleTopUpErr) saleTopUpErr.classList.add('d-none');
            });
        }
        if (saleCloseTopUpBtn && saleTopUpPanel) {
            saleCloseTopUpBtn.addEventListener('click', function () {
                saleTopUpPanel.classList.add('d-none');
            });
        }

        if (saleSubmitTopUpBtn && saleTopUpPanel) {
            saleSubmitTopUpBtn.addEventListener('click', async function () {
                if (saleSubmitTopUpBtn.disabled) return;
                saleSubmitTopUpBtn.disabled = true;
                if (saleTopUpErr) saleTopUpErr.classList.add('d-none');

                const fd = new FormData();
                fd.append('__RequestVerificationToken', getSaleToken());
                fd.append('listingId', saleCheckoutRoot.dataset.listingId || '');
                fd.append('testCardId', document.getElementById('saleInlineTopUpCard')?.value || '');
                fd.append('amount', document.getElementById('saleInlineTopUpAmount')?.value || '0');
                fd.append('idempotencyKey', saleIdempKeyInput ? saleIdempKeyInput.value : '');

                try {
                    const resp = await fetch(saleTopUpPanel.dataset.submitUrl, {
                        method: 'POST',
                        body: fd,
                        headers: { 'X-Requested-With': 'XMLHttpRequest' },
                        credentials: 'same-origin'
                    });
                    const data = await resp.json();
                    if (!data.success) {
                        if (saleTopUpErr) {
                            saleTopUpErr.textContent = data.message || 'Top-up failed. Please check the selected test card or amount.';
                            saleTopUpErr.classList.remove('d-none');
                        }
                        if (saleIdempKeyInput && window.crypto && typeof window.crypto.randomUUID === 'function') {
                            saleIdempKeyInput.value = window.crypto.randomUUID().replace(/-/g, '');
                        }
                        return;
                    }

                    const fmt = function (v) {
                        return 'EGP ' + Number(v).toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
                    };

                    [saleBalanceDisplay, saleSummaryBalanceDisplay].forEach(function (el) {
                        if (!el) return;
                        el.textContent = fmt(data.newBalance);
                        el.classList.remove('text-danger', 'text-success');
                        el.classList.add(data.hasSufficientFunds ? 'text-success' : 'text-danger');
                    });

                    saleWalletSufficient = !!data.hasSufficientFunds;

                    if (data.hasSufficientFunds) {
                        if (saleShortfallBox) saleShortfallBox.classList.add('d-none');
                        if (saleSummaryShortfallRow) saleSummaryShortfallRow.classList.add('d-none');
                        if (saleSufficientBox) saleSufficientBox.classList.remove('d-none');
                        saleTopUpPanel.classList.add('d-none');
                    } else {
                        if (saleShortfallAmt) saleShortfallAmt.textContent = fmt(data.shortfall);
                        if (saleSummaryShortfallAmt) saleSummaryShortfallAmt.textContent = fmt(data.shortfall);
                        const amtInput = document.getElementById('saleInlineTopUpAmount');
                        if (amtInput) amtInput.value = Number(data.shortfall).toFixed(2);
                    }

                    if (saleTopUpBanner) {
                        saleTopUpBanner.textContent = data.message;
                        saleTopUpBanner.classList.remove('d-none');
                    }

                    if (saleIdempKeyInput && window.crypto && typeof window.crypto.randomUUID === 'function') {
                        saleIdempKeyInput.value = window.crypto.randomUUID().replace(/-/g, '');
                    }

                    refreshSalePayButton();
                } catch (err) {
                    if (saleTopUpErr) {
                        saleTopUpErr.textContent = 'Could not reach server for top-up. Please try again.';
                        saleTopUpErr.classList.remove('d-none');
                    }
                } finally {
                    saleSubmitTopUpBtn.disabled = false;
                }
            });
        }

        if (checkoutForm && salePayBtn) {
            checkoutForm.addEventListener('submit', function () {
                if (salePayBtn.dataset.submitting === '1') {
                    return false;
                }
                salePayBtn.dataset.submitting = '1';
            });
        }
    }

    // 13. Sale Transaction Live Polling (Buyer & Seller views)
    const saleTxRoot = document.getElementById('saleTransactionRoot');
    if (saleTxRoot && saleTxRoot.dataset.shouldPoll === 'true' && saleTxRoot.dataset.pollUrl) {
        const initialStatus = saleTxRoot.dataset.status || '';
        const initialPaymentStatus = saleTxRoot.dataset.paymentStatus || '';
        const initialBuyerReceipt = saleTxRoot.dataset.buyerReceipt === 'true';

        const salePollTimer = setInterval(async function () {
            if (document.hidden || document.querySelector('.modal.show')) return;
            try {
                const resp = await fetch(saleTxRoot.dataset.pollUrl, {
                    headers: { 'X-Requested-With': 'XMLHttpRequest' },
                    credentials: 'same-origin'
                });
                if (!resp.ok) return;
                const state = await resp.json();

                if (state.status !== initialStatus ||
                    state.paymentStatus !== initialPaymentStatus ||
                    !!state.buyerReceiptConfirmed !== initialBuyerReceipt) {
                    clearInterval(salePollTimer);
                    window.location.reload();
                }
            } catch (e) {
                // Ignore transient polling failures
            }
        }, 3500);
    }
});
