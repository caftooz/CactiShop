"""Run only against the disposable Development database started by CI."""
import json
from urllib.error import HTTPError
from urllib.request import Request, urlopen

BASE = "http://127.0.0.1:51832/"


def request(path, token=None, method="GET", body=None, expected=200):
    headers = {"Content-Type": "application/json"}
    if token:
        headers["Authorization"] = "Bearer " + token
    data = json.dumps(body).encode() if body is not None else None
    req = Request(BASE + "api/" + path, data, headers, method=method)
    try:
        with urlopen(req, timeout=10) as response:
            status, content = response.status, response.read()
    except HTTPError as error:
        status, content = error.code, error.read()
    assert status == expected, (method, path, status, content[:250])
    return json.loads(content) if content and status == 200 else None


def login(name):
    credentials = dict(login=name, password=name)
    if name != "admin":
        request("auth/register", None, "POST", dict(credentials, confirmPassword=name))
    return request("auth/login", None, "POST", credentials)["authToken"]


def check():
    request("orders", expected=401)
    user, other, admin = map(login, ("buyer1", "buyer2", "admin"))
    request("admin/orders/all", user, expected=403)
    catalog = request("catalog?includeInactive=true", admin)
    assert len(catalog) == 30
    for item in catalog:
        with urlopen(BASE + "image/" + item["imageUrl"], timeout=5) as image:
            assert image.read(8).startswith(b"\x89PNG")
    print("Access rules and 30 catalog images OK")

    product = dict(name="Fixture", categoryId=1, description="Sample", price=600,
                   quantity=3, imagePath="apple.png", isActive=True, unitsPerPack=4)
    request("admin/catalog", admin, "POST", product, 201)
    item, = request("catalog?query=fixture&minPrice=600&maxPrice=600&categoryId=1")
    pid = item["id"]
    assert item["unitsPerPack"] == 4
    path = f"catalog/{pid}"
    favorite = f"favorites/{pid}"
    request(favorite, user, "PUT", expected=204)
    assert request("favorites", user) == [pid] and not request("favorites", other)
    request(favorite, user, "DELETE", expected=204)
    assert not request("favorites", user)
    review = path + "/reviews"
    request(review, None, "PUT", dict(rate=5, body="ok"), 401)
    request(review, user, "PUT", dict(rate=6, body="ok"), 400)
    for author, rate in [(user, 3), (user, 5), (other, 2)]:
        request(review, author, "PUT", dict(rate=rate, body="Test"), 204)
    details = request(path)
    assert details["item"]["averageRating"] == 3.5 and len(details["reviews"]) == 2
    rid = next(r["id"] for r in details["reviews"] if r["rate"] == 2)
    request(f"admin/reviews?reviewId={rid}", admin, "DELETE", expected=204)
    assert request(path)["item"]["averageRating"] == 5
    print("Favorites, moderation and average rating OK")

    point = request("admin/order-point", admin, "POST", dict(address="Pickup A"))
    point["address"] = "Pickup B"
    request("admin/order-point", admin, "PUT", point)
    assert point in request("orders/order-points", user)
    request("cart", user, "PATCH", dict(productId=pid, newQuantity=1), 200)
    line = dict(productId=pid, productQuantity=1)
    direct = dict(orderProducts=[line], buyNow=True)
    request("orders", user, "POST", dict(direct, deliveryAddress="Test"), 400)
    request("orders", user, "POST", dict(direct, orderPointId=point["id"]))
    assert request("cart", user) == {str(pid): 1}
    update = dict(product, categoryName=item["categoryName"], imageUrl="apple.png",
                  id=pid, quantity=2, price=601)
    request("admin/product", admin, "POST", update)
    request("orders", user, "POST", dict(orderProducts=[line], deliveryAddress="Test"))
    assert not request("cart", user)
    orders = request("orders?descending=true", user)
    assert [o["totalPrice"] for o in orders] == [601, 600]
    assert orders[1]["orderProducts"][0]["productPrice"] == 600
    request("admin/orders", admin, "PUT", dict(orders[0], status="Получен"))
    assert request("orders?descending=false", user)[1]["status"] == "Получен"
    request("orders", user, "POST", dict(orderProducts=[line, line], orderPointId=1), 400)
    request("admin/product?id=" + str(pid), admin, "DELETE", expected=204)
    request(path, expected=404)
    request("orders", user, "POST", dict(direct, orderPointId=1), 400)
    assert len(request("orders", user)) == 2
    request("admin/product", admin, "POST", update)
    assert request(path)["item"]["stockQuantity"] == 2
    request(favorite, user, "PUT", expected=204)
    print("Pickup, delivery, cart, stock, price history and admin OK")


if __name__ == "__main__":
    check()
