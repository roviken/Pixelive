"""Measure final alpha and visible boot identity separately from pose inputs."""
from PIL import Image, ImageChops


def bottom(alpha):
    box = alpha.getbbox()
    return None if box is None else box[3] - 1


def contours(owners, shoe, foreground, composite, row_index):
    # An integer ID buffer follows the same painter order as the limbs. Never
    # substitute the other boot's floor when this boot has disappeared.
    alpha = shoe.getchannel('A')
    assert owners.point(lambda n: 255 if n else 0).tobytes() == alpha.tobytes()
    exposed = ImageChops.subtract(alpha, foreground)
    final = composite.getchannel('A')
    assert ImageChops.multiply(final, exposed).tobytes() == exposed.tobytes()
    diff = ImageChops.difference(composite.convert('RGB'), shoe.convert('RGB'))
    assert Image.composite(diff, Image.new('RGB', shoe.size), exposed).getbbox() is None
    values = {}
    for stage, mask in [('packed', alpha), ('outfit', exposed)]:
        for i, foot in enumerate(('right','left')):
            owner = owners.point(lambda n: 255 if n == i+1 else 0)
            visible = ImageChops.multiply(mask, owner)
            values[stage+'_'+foot] = bottom(visible)
            values[stage+'_'+foot+'_area'] = visible.histogram()[255]
        # Include the centre column in the forward half, including west.
        split=49 if row_index>4 else 48
        for i, side in enumerate(('west','east')):
            lo,hi=(0,split) if i==0 else (split,96)
            region = (lo,0,hi,144)
            y = bottom(mask.crop(region))
            values[stage+'_'+side] = y
            if y is not None:
                ids = owners.crop((lo,y,hi,y+1))
                row = mask.crop((lo,y,hi,y+1))
                values[stage+'_'+side+'_id'] = '+'.join(
                    str(j) for j in (1,2) if any(k==j and a for k,a in zip(ids.getdata(),row.getdata())))
            else:
                values[stage+'_'+side+'_id'] = ''
    return values


def sequence(samples, label, baseline=False):
    for key in list(samples[0]):
        if key.endswith(('_area','_id')):
            continue
        ys = [s[key] for s in samples]
        for i,y in enumerate(ys):
            prev = ys[i-1]
            samples[i][key+'_delta'] = None if None in (prev,y) else abs(y-prev)
            if not baseline and None not in (prev,y):
                assert abs(y-prev)<=3,(label,key,i,ys)
