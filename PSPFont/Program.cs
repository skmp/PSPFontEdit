using System;
using System.Collections.Generic;
using System.Windows.Forms;
using System.IO;
using System.Runtime.InteropServices;
using System.Drawing;
using intmap = System.Collections.Generic.Dictionary<int, int>;
using intmap2d = System.Collections.Generic.Dictionary<ulong, int>;
using intlst2d = System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<ulong, int>>;

namespace PSPFont
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form1());
        }
    }

    public class FontBitmap
    {
        public FontBitmap()
        {
        }
        public FontBitmap(byte[][] arr)
        {
            bitmap = arr;
            h = arr.Length;
            if (h == 0)
                w = 0;
            else
                w = arr[0].Length;
        }
        public byte[][] bitmap;
        public int w;
        public int h;
        
        public byte[] this[int i]
        {
            get
            {
                return bitmap[i];
            }
            set
            {
                bitmap[i] = value;
            }
        }
    }

    class Fonty : Dictionary<char, FontGlyph>
    {
        public string family;
        public string style;
        public PGF_Header h;

        public FontGlyph FirstGlyph
        {
            get
            {
                FontGlyph rv = null;
                foreach (FontGlyph fg in Values)
                    rv = rv == null || fg.ucs2 < rv.ucs2 ? fg : rv;
                return rv;
            }
        }

        public FontGlyph LastGlyph
        {
            get
            {
                FontGlyph rv = null;
                foreach (FontGlyph fg in Values)
                    rv = rv == null || fg.ucs2 > rv.ucs2 ? fg : rv;
                return rv;
            }
        }
    }
    class FontGlyph
    {
        public char ucs2;

        public FontBitmap bitmap;

        public float[] advance = new float[2];
        public float[] dimmetions = new float[2];
        public float[] x_adjust = new float[2];//left/center alligned
        public float[] y_adjust = new float[2];//baseline/top alligned
        public int top;
        public int left;
        public pspGlyph pspgly;
        public uint CharType;

        public override string ToString()
        {
            return "Unicode id " + (int)ucs2 + 
                "\nBitmap W,H\n    " + bitmap.w + "\n    " + bitmap.h +
                "\nTop Left\n    " + top + "\n    " + left +
                "\nAdvance X,Y\n    " + advance[0] + "\n    " + advance[1] +
                "\nDimmetions X,Y\n    " + dimmetions[0] + "\n    " + dimmetions[1] +
                "\nX Adjust L,C\n    " + x_adjust[0] + "\n    " + x_adjust[1] +
                "\nY Adjust B,T\n    " + y_adjust[0] + "\n    " + y_adjust[1] +
                "\n" + pspgly.ToString();
        }
    }
    /*
     * PGF file format (based on intrafont source ;) )
     * 
     * 0:
     * PGF Header
     * unknown data
     * + header.header_len+(header.table1_len+header.table2_len+header.table3_len)*8:
     * Advance Map (header.advance_len*sizeof(signed long)*2)
     * ucs_shadowmap (header.shadowmap_len, header.shadowmap_bpe)
     * charmap_compr (only if header.revision == 3)
     * charmap(header.charmap_len, header.charmap_bpe)
     * charptr(header.charptr_len, header.charptr_bpe)
     * fontdata(til end of file)
     */
    unsafe class pspFont
    {
        public static Fonty LoadFont(string file)
        {
            Fonty rv = new Fonty();
            pspFont pf = new pspFont(file);
            rv.h = pf.header;
            fixed (PGF_Header* h = &pf.header)
            {
                for (int i = 0; i < 64 && h->family[i] != 0; i++)
                    rv.family += (char)h->family[i];

                for (int i = 0; i < 64 && h->style[i] != 0; i++)
                    rv.style += (char)h->style[i];
            }
            FontGlyph[] Glyphs = pf.GetChars();

            foreach (FontGlyph fg in Glyphs)
            {
                rv[fg.ucs2] = fg;
            }
            pf.file.Close();
            return rv;
        }
        static int fontmax(int ov, float fp)
        {
            int sp = (int)(fp * 64);
            return Math.Max(ov, sp);
        }
        static int fontmin(int ov, float fp)
        {
            int sp = (int)(fp * 64);
            return Math.Min(ov, sp);
        }
        static ulong intify(float[] fv)
        {
            int[] rv = new int[fv.Length];
            for (int i = 0; i < rv.Length; i++)
                rv[i] = (int)(fv[i] * 64);
            ulong uu = (uint)rv[0];
            ulong ul = (uint)rv[1];
            ulong res = (uu << 32) | ul;
            return res;
        }
        static void intify(float[] fv,intmap2d m)
        {
            ulong res = intify(fv);
            if (m.ContainsKey(res))
                m[res]++;
            else
                m.Add(res, 1);
        }
        public static intmap2d Top255(intlst2d data)
        {
            intmap2d rv = new intmap2d();
            for (int i=0;i<255 && i<data.Count;i++)
            {
                rv.Add(data[i].Key, i);
            }
            return rv;
        }
        public static intlst2d Sort(intmap2d data)
        {
            intlst2d result =
                  new intlst2d(data);
            result.Sort(
              delegate(
                KeyValuePair<ulong, int> first,
                KeyValuePair<ulong, int> second)
              {
                  return second.Value.CompareTo(first.Value);
              }
              );
            return result;
        }
        static void WriteIdxOrData(byte[] dst,ref uint b,int idx, float[] dat)
        {
            if (idx == -1)
            {
                SetV(dst, ref b, (uint)(int)(64 * dat[0]), 32);
                SetV(dst, ref b, (uint)(int)(64 * dat[1]), 32);
            }
            else
                SetV(dst, ref b, (uint)idx, 8);
        }
        static void WriteMetric(byte[] data, ref uint b, FontGlyph fg, int dim_idx, int advx_idx, int advy_idx, uint adv_idx)
        {
            //no shadow
            SetV(data, ref b, 0, 14);

            //width
            SetV(data, ref b,(uint) fg.bitmap.w, 7);
            //height
            SetV(data, ref b, (uint)fg.bitmap.h, 7);
            //left
            int left = fg.left;
            if (left < 0)
                left += 128;
            SetV(data, ref b, (uint)left, 7);
            //top
            int top = fg.top;
            if (top < 0)
                top += 128;
            SetV(data, ref b, (uint)top, 7);

            //flags
            uint flags = PGF_CHARGLYPH;
            if (dim_idx != -1)
                flags |= PGF_NO_EXTRA1;
            if (advx_idx != -1)
                flags |= PGF_NO_EXTRA2;
            if (advy_idx != -1)
                flags |= PGF_NO_EXTRA3;
            flags |= EncodeBMP(null, ref b, fg.bitmap);
            //glyph.flags = GetV(6, data, ref b);
            SetV(data, ref b, flags, 6);

            //'magic' number
            //i realy think this is some metadata about the character
            //like type, etc
            SetV(data, ref b, fg.CharType, 7);
            //shadow id
            SetV(data, ref b, 0xFFFFFFFF, 9); //no shadow !

            //byte / 26.6x2  x3
            //dim
            WriteIdxOrData(data, ref b, dim_idx, fg.dimmetions);
            //xadj
            WriteIdxOrData(data, ref b, advx_idx, fg.x_adjust);
            //yadj
            WriteIdxOrData(data, ref b, advy_idx, fg.y_adjust);

            //advance idx !
            SetV(data, ref b, adv_idx, 8);
            
            //align to dword (is this even needed ?) -> it must NOT be done :)
            //save the data !
            EncodeBMP(data, ref b, fg.bitmap);
        }
        public static void SaveFont(Fonty font, string file)
        {
            PGF_Header header = font.h;

            //basic header info
            header.header_len =(ushort) sizeof(PGF_Header);
            header.header_start = 0;

            header.pgf_id[0] = (byte)'P';
            header.pgf_id[1] = (byte)'G';
            header.pgf_id[2] = (byte)'F';
            header.pgf_id[3] = (byte)'\0';

            header.version = 6;
            header.revision = 2;

            for (int i=0;i<font.style.Length;i++)
                header.style[i] = (byte)font.style[i];

            for (int i = 0; i < font.family.Length; i++)
                header.family[i] = (byte)font.family[i];

            int max_x_adj_left = 0;      //0x00DC 0x00DF 4 sff26.6   max. left-aligned x-adjustment 
            int max_y_adj_base = 0;      //0x00E0 0x00E3 4 sff26.6   max. baseline y-adjustment 
            int min_x_adj_center = 0;    //0x00E4 0x00E7 4 sff26.6   min. center-aligned x-adjustment 
            int max_y_adj_top = 0;       //0x00E8 0x00EB 4 sff26.6   max. top-aligned y-adjustment 

            int max_x_advance = 0;       //0x00EC 0x00EF 4 sff26.6   max. x-advance 
            int max_y_advance = 0;       //0x00F0 0x00F3 4 sff26.6   max. y-advance 
            int max_x_dimension = 0;     //0x00F4 0x00F7 4 sff26.6   max. x-dimension 
            int max_y_dimension = 0;     //0x00F8 0x00FB 4 sff26.6   max. y-dimension 

            int max_bitmap_width = 0;  //0x00FC 0x00FD 2 us16   max. glyph-width in fontdata 
            int max_bitmap_height = 0; //0x00FE 0x00FF 2 us16   max. glyph-height in fontdata 

            intmap2d adj_x = new intmap2d();
            intmap2d adj_y = new intmap2d();
            intmap2d adv = new intmap2d();
            intmap2d dimms = new intmap2d();
            foreach (FontGlyph fg in font.Values)
            {
                max_x_adj_left = fontmax(max_x_adj_left, fg.x_adjust[0]);
                min_x_adj_center = fontmin(min_x_adj_center, fg.x_adjust[1]);
                intify(fg.x_adjust, adj_x);

                max_y_adj_base = fontmax(max_y_adj_base, fg.y_adjust[0]);
                max_y_adj_top = fontmax(max_y_adj_top, fg.y_adjust[1]);
                intify(fg.y_adjust,adj_y);

                max_x_advance = fontmax(max_x_advance, fg.advance[0]);
                max_y_advance = fontmax(max_y_advance, fg.advance[1]);
                intify(fg.advance,adv);

                max_x_dimension = fontmax(max_x_dimension, fg.dimmetions[0]);
                max_y_dimension = fontmax(max_y_dimension, fg.dimmetions[1]);
                intify(fg.dimmetions, dimms);

                max_bitmap_width = Math.Max(max_bitmap_width, fg.bitmap.w);
                max_bitmap_height = Math.Max(max_bitmap_height, fg.bitmap.h);
            }

            intlst2d lst_adj_x = Sort(adj_x);
            intlst2d lst_adj_y = Sort(adj_y);
            intlst2d lst_adv = Sort(adv);
            intlst2d lst_dimms = Sort(dimms);

            adj_x = Top255(lst_adj_x);
            adj_y = Top255(lst_adj_y);
            adv = Top255(lst_adv);
            dimms = Top255(lst_dimms);

            header.max_x_adj_left = max_x_adj_left;
            header.min_x_adj_center = min_x_adj_center;

            header.max_y_adj_base = max_y_adj_base;
            header.max_y_adj_top = max_y_adj_top;

            header.max_x_advance = max_x_advance;
            header.max_y_advance = max_y_advance;

            header.max_x_dimension = max_x_dimension;
            header.max_y_dimension = max_y_dimension;

            header.max_bitmap_width = (ushort)max_bitmap_width;
            header.max_bitmap_height = (ushort)max_bitmap_height;

            //no shadows :p
            header.shadowmap_bpe = 0;
            header.shadowmap_len = 0;
            header.shadowscale[0] = 64;//1.0
            header.shadowscale[1] = 64;//1.0

            //fill in data table info
            header.x_adjust_table_len = (byte)adj_x.Count;
            header.y_adjust_table_len = (byte)adj_y.Count;
            header.advance_table_len = (byte)adv.Count;
            header.dimension_table_len = (byte)dimms.Count;

            //charptr
            header.charptr_len = (uint)font.Values.Count;
            header.charptr_bpe = 0;//wil be filled out later

            //charmap
            header.charmap_min = font.FirstGlyph.ucs2;
            header.charmap_max = font.LastGlyph.ucs2;

            header.charmap_len =(uint)(header.charmap_max - header.charmap_min + 1);
            header.charmap_bpe = (uint)Math.Ceiling(Math.Log(header.charmap_len, 2));//figure out how many bits we need
            
            //rest stuff
            //dimension table
            uint[] dim_table = GetTableFromDict(dimms);
            //x adjust table
            uint[] xadj_table = GetTableFromDict(adj_x);
            //y adjust table
            uint[] yadj_table = GetTableFromDict(adj_y);
            //Advance  table
            uint[] adv_table = GetTableFromDict(adv);

            //shadow map is missing, so is charmap_compr
            //shadowmap (header.shadowmap_len, header.shadowmap_bpe)
            // charmap_compr (only if header.revision == 3)
            //?

            // charmap(header.charmap_len, header.charmap_bpe)
            //lets fill in charmap & generate chars !

            // charptr(header.charptr_len, header.charptr_bpe)
            uint[] charptr = new uint[header.charptr_len];

            uint[] charmap = new uint[header.charmap_len];
            uint charid = 0;

            //font data !
            byte[] data = new byte[16 * 1024 * 1024];//i allready use .net, overkill on memory is like saying hello .. ;)
            uint bit = 0;

            for (int i = header.charmap_min; i <= header.charmap_max; i++)
            {
                char cg = (char)i;
                if (font.ContainsKey(cg))
                {
                    charptr[charid] = bit / (4 * 8);
                    //write font metric & data !
                    WriteMetric(data, ref bit, font[cg], GetIDXVALUE(dimms, font[cg].dimmetions), GetIDXVALUE(adj_x, font[cg].x_adjust)
                        , GetIDXVALUE(adj_y, font[cg].y_adjust), (uint)adv[intify(font[cg].advance)]);

                    //allign to next dword
                    bit = ((bit + (4 * 8) - 1) / (4 * 8)) * (4 * 8);

                    charmap[i - header.charmap_min] = charid++;
                }
                else
                    charmap[i - header.charmap_min] = 0xFFFFFFFF;
            }

            if (header.charptr_len != charid) throw new Exception("Internal error!");
            
            Array.Resize(ref data, (int)bit / 8);
            //we can finaly fill this one !
            header.charptr_bpe = (uint)Math.Ceiling(Math.Log(charptr[charptr.Length - 1], 2));

            //OK, done building the font
            //Time to write the data !
            FileStream fs = File.OpenWrite(file);

            fwrite(fs, &header, sizeof(PGF_Header));
            fwrite(fs, dim_table);
            fwrite(fs, xadj_table);
            fwrite(fs, yadj_table);
            fwrite(fs, adv_table);
            SetTable(fs, charmap, header.charmap_bpe);
            SetTable(fs, charptr,header.charptr_bpe);
            fwrite(fs, data);

            fs.Close();
        }

        private static int GetIDXVALUE(Dictionary<ulong, int> t,float[] v)
        {
            ulong k = intify(v);
            if (t.ContainsKey(k))
                return t[k];
            else
                return -1;
        }
        private static uint[] GetTableFromDict(Dictionary<ulong, int> t)
        {
            uint[] rv = new uint[t.Count * 2];
            foreach (KeyValuePair<ulong, int> p in t)
            {
                rv[p.Value * 2] = (uint)(p.Key >> 32);
                rv[p.Value * 2 + 1] = (uint)p.Key;
            }
            return rv;
        }
        public const uint PGF_BMP_H_ROWS = 0x01;
        public const uint PGF_BMP_V_ROWS = 0x02;
        public const uint PGF_BMP_OVERLAY = 0x03;
        public const uint PGF_NO_EXTRA1 = 0x04;
        public const uint PGF_NO_EXTRA2 = 0x08;
        public const uint PGF_NO_EXTRA3 = 0x10;
        public const uint PGF_CHARGLYPH = 0x20;

        public string filename;
        public FileStream file;
        public FileStream file_out;
        public PGF_Header header;
        public byte[] unknw0;

        public uint[] advance_map;//advance id -> advance #
        public uint[] dimension_table;//advance id -> advance #
        public uint[] x_adjust_table;//advance id -> advance #
        public uint[] y_adjust_table;//advance id -> advance #

        public uint[] shadowmap;//shadow id -> shadow ptr
        public uint[] charmap;//unicode (as edited by range) -> char id
        public uint[] charptr;//char id -> char ptr
        public byte[] fontdata;

        void readExt(float[] dst, uint no_ext, byte[] data, ref int idx,uint[] table)
        {
            if (no_ext != 0)
            {
                dst[0] = (int)table[data[idx] * 2] / 64.0f;
                dst[1] = (int)table[data[idx] * 2 + 1] / 64.0f;
                idx++;
            }
            else
            {
                dst[0] = ((data[idx + 3] << 24) | (data[idx + 2] << 16) | (data[idx + 1] << 8) | (data[idx] << 0)) / 64.0f;
                idx += 4;
                dst[1] = ((data[idx + 3] << 24) | (data[idx + 2] << 16) | (data[idx + 1] << 8) | (data[idx] << 0)) / 64.0f;
                idx += 4;
            }
        }
        public FontGlyph[] GetChars()
        {
            FontGlyph[] rv = new FontGlyph[header.charptr_len];
            for (int i = 0; i < header.charmap_len; i++)
            {
                if (charmap[i] >= header.charptr_len)
                    continue;
                int charid = (int)charmap[i];

                FontGlyph fg = rv[charid] = new FontGlyph();
                pspGlyph g = fg.pspgly = GetGlyph(charid);
                byte[][] bmp = GetBMP(charid, PGF_CHARGLYPH);

                //fill in the info !
                //fg.charid = charid;
                fg.ucs2 = (char)(i+header.charmap_min);//i still need to look that up %)
                fg.top = g.top;
                fg.left = g.left;
                //bmp :)
                fg.bitmap = new FontBitmap(bmp);
                fg.CharType = g.magic;
                //basic char info
               // fg.h_adjust = 0;
               // fg.v_adjust = 0;

                //look up
                fg.advance[0] = advance_map[g.advance_idx * 2] / 64.0f;
                fg.advance[1] = advance_map[g.advance_idx * 2 + 1] / 64.0f;

                int b = 0;
                //extended char info
                readExt(fg.dimmetions, g.flags & PGF_NO_EXTRA1, g.extra_all, ref b, dimension_table);

                readExt(fg.x_adjust, g.flags & PGF_NO_EXTRA2, g.extra_all, ref b, x_adjust_table);

                readExt(fg.y_adjust, g.flags & PGF_NO_EXTRA3, g.extra_all, ref b, y_adjust_table);
            }

            return rv;
        }
        public byte[] fread(int count)
        {
            byte[] rv=new byte[count];
            file.Read(rv,0,count);
            return rv;
        }
        public void fread(void* dst, int count)
        {
            byte* rv = (byte*)dst;
            byte[] dnt = fread(count);
            for (int i = 0; i < count; i++)
            {
                rv[i]=dnt[i];
            }
        }
        public void fwrite(byte[] data)
        {
            file_out.Write(data, 0, data.Length);
        }
        public void fwrite(void* src, int count)
        {
            byte* sr = (byte*)src;
            byte[] dnt = new byte[count];
            for (int i = 0; i < count; i++)
            {
                dnt[i]=sr[i];
            }

            fwrite(dnt);
        }
        public static void fwrite(FileStream file, uint[] data)
        {
            fixed (uint* p = &data[0])
                fwrite(file, p, data.Length * 4);
        }
        public static void fwrite(FileStream file, byte[] data)
        {
            file.Write(data, 0, data.Length);
        }
        public static void fwrite(FileStream file,void* src, int count)
        {
            byte* sr = (byte*)src;
            byte[] dnt = new byte[count];
            for (int i = 0; i < count; i++)
            {
                dnt[i]=sr[i];
            }

            fwrite(file,dnt);
        }

        public uint GetV(uint n, byte[] p, ref uint b)
        {
            uint i, v = 0;
            for (i = 0; i < n; i++)
            {
                v += (uint)(((p[(b) / 8] >> (((int)b) % 8)) & 1) << (int)i);
                (b)++;
            }
            return v;
        }
         public void SetTable(uint[] table,uint n_elements, uint bp_element)
        {
            uint len_table = ((n_elements * bp_element + 31) / 32) * 4;
            byte[] raw_table = new byte[len_table];

            uint i, j = 0;
            for (i = 0; i < n_elements; i++)
            {
                SetV(raw_table, ref j, table[i], bp_element);
            }
            fwrite(raw_table);
        }
        public static void SetTable(ref uint bit, byte[] storage, uint[] table, uint n_elements, uint bp_element)
        {
            uint i = 0;
            for (i = 0; i < n_elements; i++)
            {
                SetV(storage, ref bit, table[i], bp_element);
            }
        }
        public static void SetV(byte[] arr, ref uint bit, uint val, uint len)
        {
            for (int i = 0; i < len; i++)
            {
                byte uc = arr[bit / 8];
                uc &= (byte)(~(1 << ((int)bit % 8)));
                if (0!=((val >> (int)i) & 1))
                    uc |= (byte)((1 << ((int)bit % 8)));
                arr[bit / 8] = uc;
                bit++;
            }
        }
        public uint[] GetTable(uint n_elements, uint bp_element)
        {
            uint len_table = ((n_elements * bp_element + 31) / 32) * 4;

            uint[] table = new uint[n_elements];
            byte[] raw_table = fread((int)len_table);
            uint i, j = 0;
            for (i = 0; i < n_elements; i++)
            {
                table[i] = GetV(bp_element, raw_table, ref j);
            }

            return table;
        }
        static public void SetTable(FileStream file,uint[] data, uint bp_element)
        {
            uint len_table = (((uint)data.Length * bp_element + 31) / 32) * 4;

            byte[] raw_table = new byte[len_table];
            uint b = 0;
            SetTable(ref b, raw_table, data, (uint)data.Length, bp_element);

            fwrite(file, raw_table);
        }
        /*
        public uint[] GetTable(byte[] raw_table,uint n_elements, uint bp_element)
        {
            uint i, j = 0;
            for (i = 0; i < n_elements; i++)
            {
                table[i] = GetV(bp_element, raw_table, ref j);
            }

            return table;
        }*/
        public pspFont(string filen)
        {
            this.filename = filen;
            file=File.OpenRead(filen);
            
            fixed (PGF_Header* h = &header)
            {
                fread(h, sizeof(PGF_Header));
            }
            
            unknw0 = fread(header.header_len - sizeof(PGF_Header));
            //(header.table1_len + header.table2_len + header.table3_len) * 8
            dimension_table = GetTable((uint)header.dimension_table_len * 2, 32);
            x_adjust_table = GetTable((uint)header.x_adjust_table_len * 2, 32);
            y_adjust_table = GetTable((uint)header.y_adjust_table_len * 2, 32);
            // Advance Map (header.advance_len*sizeof(signed long)*2)
            advance_map = GetTable((uint)header.advance_table_len * 2, 32);
            // ucs_shadowmap (header.shadowmap_len, header.shadowmap_bpe)
            shadowmap = GetTable(header.shadowmap_len, header.shadowmap_bpe);
            // charmap_compr (only if header.revision == 3)
            if (header.revision == 3)
                throw new Exception("header.revision==3 !");
            //?
            // charmap(header.charmap_len, header.charmap_bpe)
            charmap = GetTable(header.charmap_len, header.charmap_bpe);
            // charptr(header.charptr_len, header.charptr_bpe)
            charptr = GetTable(header.charptr_len, header.charptr_bpe);
            //font data !
            fontdata = fread((int)(file.Length-file.Position));
        }

        public int UnicodeToCharId(int unicode)
        {
            return UnicodeToCharId((char)unicode);
        }
        public int UnicodeToCharId(char unicode)
        {
            uint j, id = 0;
	        bool found = false;
            if (header.charmap_min <= unicode && header.charmap_max >= unicode)
            {
                found = true;
                id = (uint)unicode;
                id -= header.charmap_min;
            }
            /*
	        for (j = 0; j < header->charmap_compr_len && !found; j++) 
            {
                if ((ucs >= header.charmap_compr[j * 2]) && (ucs < (font->charmap_compr[j * 2] + font->charmap_compr[j * 2 + 1])))
                {
			        id += ucs - font->charmap_compr[j*2];
			        found = true;
		        } else {
			        id += font->charmap_compr[j*2+1];
		        }
	        }*/
	        if (!found) return 65535;	//char not in charmap
            id = charmap[(int)id];
	        if (id >= header.charmap_len) return 65535; //char not in fontdata or not in ASCII-cache
	        //if (font->glyph[id].width == 0 || font->glyph[id].height == 0) return 65535; //char has no valid glyph
	        return (int)id;
        }
        public pspGlyph GetGlyph(int charid)
        {
             //p.GetGlyph(listBox1.SelectedIndex
            uint j = charptr[charid] * 4 * 8;
            return GetGlyph(fontdata, ref j, PGF_CHARGLYPH);
        }
        public int FindAdvance(uint adv)
        {
            for (int i = 0; i < header.advance_table_len; i++)
                if ((advance_map[i * 2]/16) == adv)
                    return i;
            return -1;
        }
        public void SetGlyph(byte[] data, ref uint b, uint glyphtype,pspGlyph glyph)
        {
            if (0 != (glyphtype & PGF_CHARGLYPH))
            {
                (b) += 14; //skip offset pos value of shadow
            }
            else
            {
                (b) += GetV(14, data, ref b) * 8 + 14; //skip to shadow 
            }
            SetV(data, ref b, glyph.width, 7);
            SetV(data,ref b,glyph.height,7);
            //glyph.left = (int)GetV(7, data, ref b);
            //if (glyph.left >= 64) glyph.left -= 128;
            b += 7;
            //glyph.top = (int)GetV(7, data, ref b);
            //if (glyph.top >= 64) glyph.top -= 128;
            b += 7;
            SetV(data,ref b,glyph.flags,6);

            if (0 != (glyph.flags & PGF_CHARGLYPH))
            {
                /*
                //(b) += 7; //skip magic number
                glyph.magic = (byte)GetV(7, data, ref b);
                SetV(data,ref b,glyph.shadowID,9);

                glyph.extra_0_ptr = b;
                glyph.extra_0 = new byte[3];
                for (int ki = 0; ki < 3; ki++)
                    glyph.extra_0[ki] = (byte)GetV(8, data, ref b);

                if ((0 == (glyph.flags & PGF_NO_EXTRA1)))
                {
                    glyph.extra_1 = new byte[7];
                    for (int ki = 0; ki < 7; ki++)
                        glyph.extra_1[ki] = (byte)GetV(8, data, ref b);
                }

                if ((0 == (glyph.flags & PGF_NO_EXTRA2)))
                {
                    glyph.extra_2 = new byte[7];
                    for (int ki = 0; ki < 7; ki++)
                        glyph.extra_2[ki] = (byte)GetV(8, data, ref b);
                }

                if ((0 == (glyph.flags & PGF_NO_EXTRA3)))
                {
                    glyph.extra_3 = new byte[7];
                    for (int ki = 0; ki < 7; ki++)
                        glyph.extra_3[ki] = (byte)GetV(8, data, ref b);
                }


                glyph.advace_index = b;
                uint idx = GetV(8, data, ref b) * 2;

                glyph.advance = (int)advance_map[idx] / 16;
                glyph.advance_other = (int)advance_map[idx + 1] / 16;
                */
            }
            else
            {
                // glyph.shadowID = 65535;
                // glyph.advance = 0;
            }
           // glyph.ptr = (b) / 8;
            //return glyph;
        }
        public pspGlyph GetGlyph(byte[] data, ref uint b, uint glyphtype) 
        {
            pspGlyph glyph = new pspGlyph();
            if (0!=(glyphtype & PGF_CHARGLYPH)) {
                (b) += 14; //skip offset pos value of shadow
            } else {
                (b) += GetV(14,data,ref b)*8+14; //skip to shadow 
            }
            glyph.width = GetV(7, data, ref b);
            glyph.height = GetV(7, data, ref b);
            glyph.left = (int)GetV(7, data, ref b);
            if (glyph.left >= 64) glyph.left -= 128;
            glyph.top = (int)GetV(7, data, ref b);
            if (glyph.top >= 64) glyph.top -= 128;
            glyph.flags = GetV(6, data, ref b);

            if (0!=(glyph.flags & PGF_CHARGLYPH)) 
            {
                //(b) += 7; //skip magic number
                glyph.magic = (byte)GetV(7, data, ref b);
                glyph.shadowID = GetV(9, data, ref b);

                int alllen = 3;
                glyph.extra_0_ptr = b;
                glyph.extra_0 = new byte[3];
                for (int ki=0;ki<3;ki++)
                    glyph.extra_0[ki]=(byte)GetV(8,data,ref b);
                
                if ((0 == (glyph.flags & PGF_NO_EXTRA1)))
                {
                    alllen += 7;
                    glyph.extra_1 = new byte[7];
                    for (int ki=0;ki<7;ki++)
                        glyph.extra_1[ki] = (byte)GetV(8, data, ref b);
                }

                if ((0 == (glyph.flags & PGF_NO_EXTRA2)))
                {
                    alllen += 7;
                    glyph.extra_2 = new byte[7];
                    for (int ki=0;ki<7;ki++)
                        glyph.extra_2[ki] = (byte)GetV(8, data, ref b);
                }

                if ((0 == (glyph.flags & PGF_NO_EXTRA3)))
                {
                    alllen += 7;
                    glyph.extra_3 = new byte[7];
                    for (int ki=0;ki<7;ki++)
                        glyph.extra_3[ki] = (byte)GetV(8, data, ref b);
                }
                glyph.extra_all = new byte[alllen];
                int eix=0;

                for (int i = 0; i < 3; i++)
                {
                    glyph.extra_all[eix++] = glyph.extra_0[i];
                }

                byte[] ear = glyph.extra_1;
                for (int i = 0; i < 7 & ear != null; i++)
                {
                    glyph.extra_all[eix++] = ear[i];
                }
                
                ear = glyph.extra_2;
                for (int i = 0; i < 7 & ear != null; i++)
                {
                    glyph.extra_all[eix++] = ear[i];
                }
                
                ear = glyph.extra_3;
                for (int i = 0; i < 7 & ear != null; i++)
                {
                    glyph.extra_all[eix++] = ear[i];
                }

                glyph.advace_index = b;
                uint idx=GetV(8, data, ref b) * 2;
                glyph.advance_idx = (int)idx / 2;
                glyph.advance = (int)advance_map[idx] / 16;
                glyph.advance_other = (int)advance_map[idx + 1] / 16;
            } else {
		       // glyph.shadowID = 65535;
               // glyph.advance = 0;
            }    
	        glyph.ptr = (b)/8;
            return glyph;
        }
        public pspShadowGlyph GetShadowGlyph(byte[] data, ref uint b, uint glyphtype)
        {
            pspShadowGlyph glyph = new pspShadowGlyph();
            
            (b) += GetV(14, data, ref b) * 8 + 14; //skip to shadow //wtf ?
            
            glyph.width = GetV(7, data, ref b);
            glyph.height = GetV(7, data, ref b);
            glyph.left = (int)GetV(7, data, ref b);
            if (glyph.left >= 64) glyph.left -= 128;
            glyph.top = (int)GetV(7, data, ref b);
            if (glyph.top >= 64) glyph.top -= 128;
            glyph.flags = GetV(6, data, ref b);

            return glyph;
        }
        public int GetLen(int charid)
        {
            int len = 0;
            /*if (charptr.Length>=(1+charid))
                len = charptr[charid] - charptr[charid + 1];
            else*/
            len = (int)(charptr[charid+1] - charptr[charid]);
            return len*4;
        }

        static byte[] unwarp(FontBitmap img, bool H)
        {
            byte[] rv = new byte[img.w * img.h];
            int op = 0;
            if (H)
            {
                for (int y = 0; y < img.h; y++)
                    for (int x = 0; x < img.w; x++)
                        rv[op++] = img[y][x];
            }
            else
            {
                for (int x = 0; x < img.w; x++)
                    for (int y = 0; y < img.h; y++)
                        rv[op++] = img[y][x];
            }
            return rv;

        }
        static int SameCount(byte[] data, int pbase)
        {
            int rv = 1;
            if (pbase >= data.Length)
                return 0;

            int val = data[pbase++];
            while (pbase < data.Length && data[pbase++] == val && rv<8)
                rv++;
            return rv;
        }
        static int RleEnc(byte[] data,byte[] dst,ref uint bop)
        {
            int pbase = 0;
            int outc = 0;

            while (pbase < data.Length)
            {
                int rv = SameCount(data,pbase);
                if (rv == 1)
                {
                    int dc = 1;
                    while (dc < 8 && SameCount(data, pbase+dc) == 1)
                        dc++;
                    outc += 4 + 4 * dc;//4 count,dc payload

                    if (dst!=null)
                    {
                        SetV(dst, ref bop, (uint)(15 - (dc - 1)), 4);

                        for (int i = 0; i < dc; i++)
                            SetV(dst, ref bop, data[pbase + i], 4);
                    }
                    pbase += dc;
                }
                else
                {
                    if (dst != null)
                    {
                        SetV(dst, ref bop, (uint)(rv - 1), 4);
                        SetV(dst, ref bop, data[pbase], 4);
                    }
                    pbase += rv;
                    outc += 8;//4 count, 4 payload
                }
            }
            return outc;
        }
        void makespace(byte[] arr, int charid,int bits)
        {
            int ptr = (int)charptr[charid]*4;
            int charn = charid + 1;
            int sz;
            if (charn > charptr.Length)
            {
                sz = arr.Length - ptr;
            }
            else
            {
                sz = (int)charptr[charn] * 4 - ptr;
            }
            int bytes = (bits + 7) / 8;
            bytes = ((bytes + 3) / 4) * 4;
            if (bytes <= sz)
            {
                return;
            }
            else
            {
                int mored = (bytes - sz);
                Array.Resize(ref arr, arr.Length + mored);
                for (int i = charn; i < charptr.Length; i++)
                {
                    charptr[i] += (uint)mored;
                }
                if (charn > charptr.Length)
                {
                    for (int i=arr.Length-1;i>=   charptr[i];i++)
                    {
                        arr[i] = arr[i - mored];
                    }
                }
            }

        }
        public static uint EncodeBMP(byte[] dst, ref uint b, FontBitmap img)
        {
            byte[] uwh = unwarp(img, true);
            byte[] uwv = unwarp(img, false);
            uint ddddd = 0;
            int hrc = RleEnc(uwh, null, ref ddddd);
            int vrc = RleEnc(uwv, null, ref ddddd);
            uint rv;

            byte[] data;
            int l = 0;
            if (vrc >= hrc)
            {
                //use h-rows
                data = uwh;
                l = hrc;
                rv= PGF_BMP_H_ROWS;
            }
            else
            {
                //use v-rows
                data = uwv;
                l = vrc;
                rv = PGF_BMP_V_ROWS;
            }
            if (dst!=null)
            {
                RleEnc(data, dst, ref b);
            }
            return rv;
        }
        public void SetBMP(int charid, byte[][] img)
        {
            /*
            byte[] uwh=unwarp(img,true);
            byte[] uwv=unwarp(img,false);
            int hrc = RleEnc(uwh,null,0);
            int vrc = RleEnc(uwv, null, 0);
            pspGlyph glyph = GetGlyph(charid);

            byte[] data;
            glyph.flags &= ~(PGF_BMP_H_ROWS | PGF_BMP_V_ROWS);
            int l=0;
            if (vrc >= hrc)
            {
                //use h-rows
                data = uwh;
                l=hrc;
                glyph.flags |= PGF_BMP_H_ROWS;
            }
            else
            {
                //use v-rows
                data = uwv;
                l=vrc;
                glyph.flags |= PGF_BMP_V_ROWS;
            }
            makespace(fontdata, charid, l);
            glyph.width=(uint)img[0].Length;
            glyph.height = (uint)img.Length;
            uint bop = glyph.ptr * 8;
            RleEnc(data, fontdata,  bop);
            bop = charptr[charid] * 4 * 8;
            SetGlyph(fontdata, ref bop, PGF_CHARGLYPH, glyph);
            */
        }
        public byte[][] GetBMP(int charid, uint glyphtype)
        {
            pspGlyph glyph = GetGlyph(charid);
            
            //g.FillRectangle(Brushes.Blue, 32, 24 - glyph.advance_other, glyph.advance_other, 4);
            
            //if (0 != (glyph.flags & PGF_CACHED)) return 1;
            uint b = glyph.ptr * 8;

            byte[][] rv = new byte[glyph.height][];
            for (int i = 0; i < glyph.height; i++)
                rv[i] = new byte[glyph.width];

            if (glyph.width > 0 && glyph.height > 0)
            {
                if (!(0!=(glyph.flags & PGF_BMP_H_ROWS)) != !(0!=(glyph.flags & PGF_BMP_V_ROWS)))
                { //H_ROWS xor V_ROWS
                    /*
                    if ((font->texX + glyph.width + 1) > font->texWidth)
                    {
                        font->texY += font->texYSize + 1;
                        font->texX = 1;
                    }
                    if ((font->texY + glyph.height + 1) > font->texHeight)
                    {
                        font->texY = 1;
                        font->texX = 1;
                    }
                    
                    glyph.x = font->texX;
                    glyph.y = font->texY;
                    */

                    /*draw bmp*/
                    int i = 0, j, xx, yy;
                    uint nibble, value = 0;
                    int glyph_pixels = (int)(glyph.width * glyph.height);
                    
                    while (i < glyph_pixels)
                    {
                        nibble = GetV(4, fontdata, ref b);
                        int count;

                        bool singe_color = nibble < 8;

                        if (singe_color)
                            count = (int)nibble;
                        else
                            count = 15 - (int)nibble;

                        if (singe_color) 
                            value = GetV(4, fontdata, ref b);

                        for (j = 0;j<=count;j++)
                        {
                            //if we are done !
                            if (i >= glyph_pixels)
                                break;

                            if (!singe_color) 
                                value = GetV(4, fontdata,ref b);

                            if (0!=(glyph.flags & PGF_BMP_H_ROWS))
                            {
                                xx = (int)(i % glyph.width);
                                yy = (int)(i / glyph.width);
                            }
                            else
                            {
                                xx = (int)(i / glyph.height);
                                yy = (int)(i % glyph.height);
                            }
                            rv[yy][xx] = (byte)value;
                            i++;
                        }
                    }
                }
                else return null; //transposition=0 or overlay glyph
            }
            else
            {
                //glyph->x = 0;
                //glyph->y = 0;
            }
            //glyph->flags |= PGF_CACHED;
            return rv;
        }


        public void Save(string p)
        {
            file_out = File.OpenWrite(p);

            fixed (PGF_Header* h = &header)
            {
                fwrite(h, sizeof(PGF_Header));
            }

            //unknw0 = fread(header.header_len + (header.table1_len + header.table2_len + header.table3_len) * 8 - sizeof(PGF_Header));
            fwrite(unknw0);
            
            // Advance Map (header.advance_len*sizeof(signed long)*2)
            //advance_map = GetTable((uint)header.advance_len * 2, 32);
            SetTable(advance_map, (uint)header.advance_table_len * 2, 32);
            // ucs_shadowmap (header.shadowmap_len, header.shadowmap_bpe)
            //shadowmap = GetTable(header.shadowmap_len, header.shadowmap_bpe);
            SetTable(shadowmap,header.shadowmap_len, header.shadowmap_bpe);
            // charmap_compr (only if header.revision == 3)
            if (header.revision == 3)
                throw new Exception("header.revision==3 !");
            //?
            // charmap(header.charmap_len, header.charmap_bpe)
            //charmap = GetTable(header.charmap_len, header.charmap_bpe);
            SetTable(charmap, header.charmap_len, header.charmap_bpe);
            // charptr(header.charptr_len, header.charptr_bpe)
            //charptr = GetTable(header.charptr_len, header.charptr_bpe);
            SetTable(charptr, header.charptr_len, header.charptr_bpe);
            //font data !
            //fontdata = fread((int)(file.Length - file.Position));
            fwrite(fontdata);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    unsafe struct PGF_Header
    {
        public ushort header_start;
        public ushort header_len;
        public fixed byte pgf_id[4];
        public uint revision;
        public uint version;
        public uint charmap_len;
        public uint charptr_len;
        public uint charmap_bpe;
        public uint charptr_bpe;
        public fixed byte junk00[21];
        public fixed byte family[64];
        public fixed byte style[64];
        public fixed byte junk01[1];
        public ushort charmap_min;
        public ushort charmap_max;
        public fixed byte junk02[26];
        public uint junk03;
        public uint junk04;
        public int max_x_adj_left;      //0x00DC 0x00DF 4 sff26.6   max. left-aligned x-adjustment 
        public int max_y_adj_base;      //0x00E0 0x00E3 4 sff26.6   max. baseline y-adjustment 
        public int min_x_adj_center;    //0x00E4 0x00E7 4 sff26.6   min. center-aligned x-adjustment 
        public int max_y_adj_top;       //0x00E8 0x00EB 4 sff26.6   max. top-aligned y-adjustment 

        public int max_x_advance;       //0x00EC 0x00EF 4 sff26.6   max. x-advance 
        public int max_y_advance;       //0x00F0 0x00F3 4 sff26.6   max. y-advance 
        public int max_x_dimension;     //0x00F4 0x00F7 4 sff26.6   max. x-dimension 
        public int max_y_dimension;     //0x00F8 0x00FB 4 sff26.6   max. y-dimension 

        public ushort max_bitmap_width;  //0x00FC 0x00FD 2 us16   max. glyph-width in fontdata 
        public ushort max_bitmap_height; //0x00FE 0x00FF 2 us16   max. glyph-height in fontdata 
        
        public ushort junk05;

        public byte dimension_table_len;
        public byte x_adjust_table_len;
        public byte y_adjust_table_len;
        public byte advance_table_len;

        public fixed byte junk06[102];

        public uint shadowmap_len;
        public uint shadowmap_bpe;
        public int junk07;
        public fixed int shadowscale[2];
        public int junk08;
        public int junk09;
        //currently no need ;
    }

    public struct pspGlyph
    {
        pspFont parent;
        int charid;

        public uint width;      //in pixels
        public uint height;     //in pixels
        public int left;                //in pixels
        public int top;                 //in pixels
        public uint shadowID;  //to look up in shadowmap

        public uint flags;
       public int advance;             //in quarterpixels
        public int advance_other;             //in quarterpixels
        public uint advace_index;
        public int advance_idx;
        public uint ptr;        //offset 
        public uint extra_0_ptr;
        public byte[] extra_0;
        public byte[] extra_1;
        public byte[] extra_2;
        public byte[] extra_3;
        public byte[] extra_all;
        public byte magic;
        public byte[] texture;

        public override string ToString()
        {
            String rv= "Width " + width.ToString() + "\nHeight " + height.ToString() + "\nTop " + top.ToString() + "\nFlags " + flags.ToString() + "\nShadow ID " + shadowID.ToString() + "\nAdvance " + ((float)advance / 4).ToString() + "\nAdvance Other " + ((float)advance_other / 4).ToString() + "\nptr " + ptr;

            rv += "\nMagic " + magic;
            rv += "\n";
            int vv = magic;
            for (int i = 0; i < 7; i++)
            {
                rv += vv & 1;
                vv >>= 1;
            }
            return rv;
        }
    }

    public struct pspShadowGlyph
    {
        pspFont parent;
        int shadowid;
        
        public uint width;      //in pixels
        public uint height;     //in pixels
        public int left;                //in pixels
        public int top;                 //in pixels

        public uint flags;
        public int advance;             //in quarterpixels
        public int advance_other;             //in quarterpixels
        public uint advace_index;
        public uint ptr;        //offset 
        public uint extra_0_ptr;
        public byte[] extra_0;
        public byte[] extra_1;
        public byte[] extra_2;
        public byte[] extra_3;
        public byte magic;
        public byte[] texture;

        public override string ToString()
        {
            String rv = "Width " + width.ToString() + "\nHeight " + height.ToString() + "\nTop " + top.ToString() + "\nFlags " + flags.ToString() + "\nShadow ID " + "\nAdvance " + ((float)advance / 4).ToString() + "\nAdvance Other " + ((float)advance_other / 4).ToString() + "\nptr " + ptr;

            rv += "\nMagic " + magic;

            for (int i = 0; i < 3; i++)
                rv += "\nExtra0 " + extra_0[i];

            if (extra_1 != null)
            {
                for (int i = 0; i < 7; i++)
                    rv += "\nExtra1 " + extra_1[i];
            }
            if (extra_2 != null)
            {
                for (int i = 0; i < 7; i++)
                    rv += "\nExtra2 " + extra_2[i];
            }
            if (extra_3 != null)
            {
                for (int i = 0; i < 7; i++)
                    rv += "\nExtra3 " + extra_3[i];
            }
            return rv;
        }
    }
    

}