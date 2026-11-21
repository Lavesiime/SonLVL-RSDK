using SonicRetro.SonLVL.API;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;

namespace S1FObjectDefinitions.LZ
{
	class WaterPlane : ObjectDefinition
	{
		private PropertySpec[] properties = new PropertySpec[3];
		private Sprite[] sprites = new Sprite[5];
		
		public override void Init(ObjectData data)
		{
			// this object got a new debug vis in the latest Forever version, but.. gonna be honest, i feel like it's hard to understand
			// (ie the "low" icon is used for the one that moves the player to the high player)
			// so.. we'll stick with doing original stuff here instead :p
			
			BitmapBits sheet = LevelData.GetSpriteSheet("Global/Display.gif");
			Sprite arrowRight = new Sprite(sheet.GetSection(1, 190, 16, 14), -8, -7 + 8);
			Sprite arrowLeft = new Sprite(sheet.GetSection(17, 176, 16, 14), -8, -7 + 8);
			Sprite iconW = new Sprite(sheet.GetSection(165, 141, 16, 16), -8, -8); // water
			Sprite iconL = new Sprite(sheet.GetSection(222, 239, 16, 16), -8, -8); // land
			
			// These match with the left-hand column in the dict below (0x00 is 0, 0x01 is 1, 0x10 is 2, and 0x11 is 3)
			
			// For these, let's indicate where the water is rather than drawing "high" or "low"
			
			// 0x00: Both low
			// Just draw the water icon for the entire length
			sprites[0] = new Sprite(new Sprite(iconW, 0, -8), new Sprite(iconW, 0, 8));
			
			// 0x01: Low left, high right
			// So, let's draw the water icon with the arrow pointing to the left (where the water is)
			sprites[1] = new Sprite(arrowLeft, new Sprite(iconW, 0, -8));
			
			// 0x10: High left, low right
			// So, let's draw the water icon with the arrow pointing to the right (where the water is again)
			sprites[2] = new Sprite(arrowRight, new Sprite(iconW, 0, -8));
			
			// 0x11: Both high
			// Just draw the L icon instead, for "land" (even if that's not really obvious or clear at all, we gotta make do with what we got :p)
			sprites[3] = new Sprite(new Sprite(iconL, 0, -8), new Sprite(iconL, 0, 8));
			
			// (if only we lived in S2 where path swappers had the "draw order only" flag, then we wouldn't need any of this..)
			
			// object icon :p
			sprites[4] = iconW;
			
			properties[0] = new PropertySpec("Size", typeof(int), "Extended",
				"How tall the Water Plane should be.", null,
				(obj) => obj.PropertyValue & 0x1e,
				(obj, value) => obj.PropertyValue = (byte)((obj.PropertyValue & ~0x1e) | Math.Min(Math.Max((int)value & ~1, 2), 0x1e)));
			
			// with how the object is set up, having a flag for when values are combined instead of just keeping them separate like PSwitches do,
			// it's easier to just store the value combinations in a lil dict like this:
			// key format:
			// - left digit (0x10): left draw order (0x10 = high, 0x00 = low)
			// - right digit (0x01): right draw order (0x01 = high, 0x00 = low)
			// value format:
			// - left digit (0x20): "object.behaviour" value
			// - right digit (0x01): "object.waterSide" value
			// (turns out you can't use 0b in this C# version, huh :p)
			Dictionary<int, int> indexes = new Dictionary<int, int>
			{
				// When both sides are the same, the object sets "object.behaviour" (or the upper 3 bits in prop val) to a non-zero value
				{0x11, 0x20}, // high both sides: behaviour set, water side not set
				{0x00, 0x21}, // low both sides:  behaviour set, water side set
				
				// Otherwise, when the two sides are different, object.behaviour is kept at zero, and..
				{0x10, 0x00}, // high left, low right: water side not set
				{0x01, 0x01}  // low left, high right: water side set
			};
			
			properties[1] = new PropertySpec("Left Draw Order", typeof(int), "Extended",
				"Which draw layer is to the left.", null, new Dictionary<string, int>
				{
					{ "Low Layer", 0 },
					{ "High Layer", 1 }
				},
				(obj) => indexes.GetKey(((obj.PropertyValue > 0x1f) ? 0x20 : 0) | (obj.PropertyValue & 1)) >> 4,
				(obj, value) => obj.PropertyValue = (byte)((obj.PropertyValue & 0x1e) | indexes[((int)value << 4) | (int)properties[2].GetValue(obj)]));
			
			properties[2] = new PropertySpec("Right Draw Order", typeof(int), "Extended",
				"Which draw layer is to the right.", null, new Dictionary<string, int>
				{
					{ "Low Layer", 0 },
					{ "High Layer", 1 }
				},
				(obj) => indexes.GetKey(((obj.PropertyValue > 0x1f) ? 0x20 : 0) | (obj.PropertyValue & 1)) & 1,
				(obj, value) => obj.PropertyValue = (byte)((obj.PropertyValue & 0x1e) | indexes[(int)value | ((int)properties[1].GetValue(obj) << 4)]));
		}

		public override ReadOnlyCollection<byte> Subtypes
		{
			get { return new ReadOnlyCollection<byte>(new byte[] {0x08, 0x29, 0x09, 0x28}); }
		}
		
		public override byte DefaultSubtype
		{
			get { return 0x29; }
		}
		
		public override PropertySpec[] CustomProperties
		{
			get { return properties; }
		}
		
		public override Sprite Image
		{
			get { return sprites[4]; }
		}

		public override string SubtypeName(byte subtype)
		{
			// cba to do this properly i've been working on this single object for over an hour i just want to be free
			switch (subtype)
			{
				case 0x08: return "Water on Right";
				case 0x29: return "Water on Both Sides";
				case 0x09: return "Water on Left";
				case 0x28: return "Land on Both Sides";
				default: return "Water Plane";
			}
		}

		public override Sprite SubtypeImage(byte subtype)
		{
			// see above note i give up
			switch (subtype)
			{
				case 0x08: return sprites[2];
				case 0x29: return sprites[0];
				case 0x09: return sprites[1];
				case 0x28: return sprites[3];
				default: return sprites[4];
			}
		}

		public override Sprite GetSprite(ObjectEntry obj)
		{
			int frame = ((int)properties[1].GetValue(obj) << 1) | ((int)properties[2].GetValue(obj));
			//LevelData.Log("" + frame + " prop 1: " + (int)properties[1].GetValue(obj) + " prop 2: " + (int)properties[2].GetValue(obj));
			int length = Math.Max(obj.PropertyValue & 0x1e, 1); // yeah a 1 length is impossible but also we don't want a blank icon
			if (length == 1)
				return sprites[frame];
			
			List<Sprite> sprs = new List<Sprite>();
			for (int i = 0; i < length; i += 2)
				sprs.Add(new Sprite(sprites[frame], 0, i * -16));
			
			return new Sprite(sprs.ToArray());
		}
	}
}