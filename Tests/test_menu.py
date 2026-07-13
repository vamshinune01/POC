import urllib.request
import urllib.error
import json
import time

def run_tests(base_url, token, restaurant_id):
    passed = 0
    failed = 0
    results = []

    def request(url, method, payload=None):
        req_data = json.dumps(payload).encode('utf-8') if payload else None
        headers = {'Content-Type': 'application/json', 'Authorization': f"Bearer {token}"}
        req = urllib.request.Request(url, data=req_data, method=method, headers=headers)
        try:
            with urllib.request.urlopen(req) as r:
                return True, r.status, json.loads(r.read().decode('utf-8'))
        except urllib.error.HTTPError as e:
            try:
                body = json.loads(e.read().decode('utf-8'))
            except Exception:
                body = {}
            return False, e.code, body
        except Exception as e:
            return False, 500, {"errors": [str(e)]}

    unique_suffix = int(time.time())
    seeded_spice_id = "11111111-2222-2222-2222-222222222222"  # Medium

    # ═══════════════════════════════════════════════════════
    # CATEGORY TESTS (3 Endpoints)
    # ═══════════════════════════════════════════════════════
    cat_id = None

    # 1. Create Category (POST)
    success, code, body = request(
        f"{base_url}/api/menucategories", "POST",
        {"restaurantId": restaurant_id, "name": f"Cat_{unique_suffix}", "description": "Test Category", "displayOrder": 1}
    )
    if success and code in [200, 201]:
        cat_id = body["data"]["id"]
        passed += 1
        results.append(("Create Category", True, None))
    else:
        failed += 1
        results.append(("Create Category", False, f"Code: {code} {body}"))

    # 2. Get Categories (GET ?restaurantId=...)
    if cat_id:
        success, code, body = request(f"{base_url}/api/menucategories?restaurantId={restaurant_id}", "GET")
        if success and code == 200 and any(c["id"] == cat_id for c in body["data"]):
            passed += 1
            results.append(("Get Categories List", True, None))
        else:
            failed += 1
            results.append(("Get Categories List", False, f"Code: {code} {body}"))
    else:
        failed += 1
        results.append(("Get Categories List", False, "Skipped"))

    # 3. Update Category (PUT)
    if cat_id:
        success, code, body = request(
            f"{base_url}/api/menucategories/{cat_id}", "PUT",
            {"id": cat_id, "restaurantId": restaurant_id, "name": f"Cat_{unique_suffix} (Updated)", "displayOrder": 2}
        )
        if success and code == 200 and body["data"]["name"] == f"Cat_{unique_suffix} (Updated)":
            passed += 1
            results.append(("Update Category", True, None))
        else:
            failed += 1
            results.append(("Update Category", False, f"Code: {code} {body}"))
    else:
        failed += 1
        results.append(("Update Category", False, "Skipped"))

    # ═══════════════════════════════════════════════════════
    # SPICE LEVEL TESTS (2 Endpoints — read-only seeded data)
    # ═══════════════════════════════════════════════════════

    # 4. Get All Spice Levels (GET)
    success, code, body = request(f"{base_url}/api/spicelevels", "GET")
    if success and code == 200 and len(body["data"]) > 0:
        passed += 1
        results.append(("Get Spice Levels List", True, None))
    else:
        failed += 1
        results.append(("Get Spice Levels List", False, f"Code: {code} {body}"))

    # 5. Get Spice Level by ID (GET)
    success, code, body = request(f"{base_url}/api/spicelevels/{seeded_spice_id}", "GET")
    if success and code == 200 and body["data"]["name"] == "Medium":
        passed += 1
        results.append(("Get Spice Level By ID", True, None))
    else:
        failed += 1
        results.append(("Get Spice Level By ID", False, f"Code: {code} {body}"))

    # ═══════════════════════════════════════════════════════
    # ADD-ON TESTS (4 Endpoints)
    # ═══════════════════════════════════════════════════════
    addon_id = None          # linked to menu item (can't delete directly)
    orphan_addon_id = None   # not linked to any item (for delete test)

    # 6. Create Add-on (POST) — linked to menu item
    success, code, body = request(
        f"{base_url}/api/addons", "POST",
        {"restaurantId": restaurant_id, "name": f"Addon_{unique_suffix}", "description": "Test Addon", "price": 2.00, "isAvailable": True}
    )
    if success and code in [200, 201]:
        addon_id = body["data"]["id"]
        passed += 1
        results.append(("Create Add-on", True, None))
    else:
        failed += 1
        results.append(("Create Add-on", False, f"Code: {code} {body}"))

    # 7. Get Add-ons List (GET ?restaurantId=...)
    if addon_id:
        success, code, body = request(f"{base_url}/api/addons?restaurantId={restaurant_id}", "GET")
        if success and code == 200 and any(a["id"] == addon_id for a in body["data"]):
            passed += 1
            results.append(("Get Add-ons List", True, None))
        else:
            failed += 1
            results.append(("Get Add-ons List", False, f"Code: {code} {body}"))
    else:
        failed += 1
        results.append(("Get Add-ons List", False, "Skipped"))

    # 8. Update Add-on (PUT)
    if addon_id:
        success, code, body = request(
            f"{base_url}/api/addons/{addon_id}", "PUT",
            {"id": addon_id, "restaurantId": restaurant_id, "name": f"Addon_{unique_suffix} (Updated)", "price": 2.50}
        )
        if success and code == 200 and body["data"]["name"] == f"Addon_{unique_suffix} (Updated)":
            passed += 1
            results.append(("Update Add-on", True, None))
        else:
            failed += 1
            results.append(("Update Add-on", False, f"Code: {code} {body}"))
    else:
        failed += 1
        results.append(("Update Add-on", False, "Skipped"))

    # Create an orphan addon (not referenced) — used for DELETE test
    _, _, _b = request(
        f"{base_url}/api/addons", "POST",
        {"restaurantId": restaurant_id, "name": f"OrphanAddon_{unique_suffix}", "description": "Orphan", "price": 1.00, "isAvailable": True}
    )
    if _b.get("data"):
        orphan_addon_id = _b["data"]["id"]

    # ═══════════════════════════════════════════════════════
    # MENU ITEM TESTS (4 Endpoints)
    # ═══════════════════════════════════════════════════════
    item_id = None

    # 9. Create Menu Item (POST)
    if cat_id and addon_id:
        success, code, body = request(
            f"{base_url}/api/menuitems", "POST",
            {
                "restaurantId": restaurant_id,
                "categoryId": cat_id,
                "name": f"Item_{unique_suffix}",
                "description": "Test Item",
                "price": 10.00,
                "preparationTimeMinutes": 20,
                "isAvailable": True,
                "spiceLevelIds": [seeded_spice_id],
                "addOnIds": [addon_id]
            }
        )
        if success and code in [200, 201]:
            item_id = body["data"]["id"]
            passed += 1
            results.append(("Create Menu Item", True, None))
        else:
            failed += 1
            results.append(("Create Menu Item", False, f"Code: {code} {body}"))
    else:
        failed += 1
        results.append(("Create Menu Item", False, "Skipped: prerequisites failed"))

    # 10. Get Menu Items List (GET ?restaurantId=...)
    if item_id:
        success, code, body = request(f"{base_url}/api/menuitems?restaurantId={restaurant_id}", "GET")
        if success and code == 200 and any(i["id"] == item_id for i in body["data"]):
            passed += 1
            results.append(("Get Menu Items List", True, None))
        else:
            failed += 1
            results.append(("Get Menu Items List", False, f"Code: {code} {body}"))
    else:
        failed += 1
        results.append(("Get Menu Items List", False, "Skipped"))

    # 11. Get Menu Item By ID (GET /{id})
    if item_id:
        success, code, body = request(f"{base_url}/api/menuitems/{item_id}", "GET")
        if success and code == 200 and body["data"]["name"] == f"Item_{unique_suffix}":
            passed += 1
            results.append(("Get Menu Item By ID", True, None))
        else:
            failed += 1
            results.append(("Get Menu Item By ID", False, f"Code: {code} {body}"))
    else:
        failed += 1
        results.append(("Get Menu Item By ID", False, "Skipped"))

    # 12. Update Menu Item (PUT)
    if item_id:
        success, code, body = request(
            f"{base_url}/api/menuitems/{item_id}", "PUT",
            {
                "id": item_id,
                "restaurantId": restaurant_id,
                "categoryId": cat_id,
                "name": f"Item_{unique_suffix} (Updated)",
                "description": "Updated description",
                "price": 12.00,
                "preparationTimeMinutes": 25,
                "isAvailable": True,
                "spiceLevelIds": [seeded_spice_id],
                "addOnIds": [addon_id]
            }
        )
        if success and code == 200 and body["data"]["name"] == f"Item_{unique_suffix} (Updated)":
            passed += 1
            results.append(("Update Menu Item", True, None))
        else:
            failed += 1
            results.append(("Update Menu Item", False, f"Code: {code} {body}"))
    else:
        failed += 1
        results.append(("Update Menu Item", False, "Skipped"))

    # ═══════════════════════════════════════════════════════
    # CONSTRAINT TESTS (Negative)
    # ═══════════════════════════════════════════════════════

    # 13. Negative: Delete category containing active items → expect 400
    if cat_id and item_id:
        success, code, body = request(f"{base_url}/api/menucategories/{cat_id}", "DELETE")
        if not success and code == 400:
            passed += 1
            results.append(("Category active-item constraint", True, None))
        else:
            failed += 1
            results.append(("Category active-item constraint", False, f"Expected 400, got {code} {body}"))
    else:
        failed += 1
        results.append(("Category active-item constraint", False, "Skipped (no item created)"))

    # 14. Negative: Delete add-on still referenced by join table → expect 400
    if addon_id and item_id:
        success, code, body = request(f"{base_url}/api/addons/{addon_id}", "DELETE")
        if not success and code == 400:
            passed += 1
            results.append(("Add-on FK reference constraint", True, None))
        else:
            failed += 1
            results.append(("Add-on FK reference constraint", False, f"Expected 400, got {code} {body}"))
    else:
        failed += 1
        results.append(("Add-on FK reference constraint", False, "Skipped (no item created)"))

    # ═══════════════════════════════════════════════════════
    # CLEANUP TESTS (Delete in correct dependency order)
    # ═══════════════════════════════════════════════════════

    # 15. Delete Menu Item
    if item_id:
        success, code, body = request(f"{base_url}/api/menuitems/{item_id}", "DELETE")
        if success and code == 200 and body["data"] is True:
            passed += 1
            results.append(("Delete Menu Item", True, None))
        else:
            failed += 1
            results.append(("Delete Menu Item", False, f"Code: {code} {body}"))
    else:
        failed += 1
        results.append(("Delete Menu Item", False, "Skipped"))

    # 16. Delete orphan Add-on (not referenced by any item)
    if orphan_addon_id:
        success, code, body = request(f"{base_url}/api/addons/{orphan_addon_id}", "DELETE")
        if success and code == 200 and body["data"] is True:
            passed += 1
            results.append(("Delete Orphan Add-on", True, None))
        else:
            failed += 1
            results.append(("Delete Orphan Add-on", False, f"Code: {code} {body}"))
    else:
        failed += 1
        results.append(("Delete Orphan Add-on", False, "Skipped"))

    # 17. Delete Category (after item removed)
    if cat_id:
        success, code, body = request(f"{base_url}/api/menucategories/{cat_id}", "DELETE")
        if success and code == 200 and body["data"] is True:
            passed += 1
            results.append(("Delete Category", True, None))
        else:
            failed += 1
            results.append(("Delete Category", False, f"Code: {code} {body}"))
    else:
        failed += 1
        results.append(("Delete Category", False, "Skipped"))

    return passed, failed, results
