// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1028:0000; signature and types are provisional.
// Calls: [USER::GETWINDOWRECT, USER::GETCLIENTRECT, USER::SHOWWINDOW, USER::ISICONIC, USER::MOVEWINDOW, FUN_1020_0956]
// Callers: [FUN_1018_0f7a, FUN_1028_03f0, INVENTORYWNDPROC, OBJLISTWNDPROC, WNDPROC]

/* WARNING: Globals starting with '_' overlap smaller symbols at the same address */

void __cdecl16far FUN_1028_0000(void)

{
  int *piVar1;
  undefined2 uVar2;
  int *piVar3;
  int iVar4;
  uint uVar5;
  int *piVar6;
  int unaff_BP;
  int iVar7;
  undefined2 unaff_CS;
  undefined2 uVar8;
  undefined2 unaff_SS;
  undefined2 uVar9;
  undefined2 uVar10;
  undefined2 uVar11;
  int local_5c [24];
  undefined1 local_2c [2];
  int local_2a;
  int local_26;
  undefined1 local_24 [2];
  int local_22;
  int local_1e;
  int local_1c;
  int local_1a;
  int local_18;
  int local_16;
  int local_14;
  int local_12;
  uint local_10;
  int local_e;
  undefined2 *local_c;
  int local_a;
  int *local_8;
  int *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
                    /* Segment:    6
                       Offset:     00013fe0
                       Length:     1554
                       Min Alloc:  1554
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  if ((DAT_10f8_4cbc != 0) && (DAT_10f8_01ca != 0)) {
    uVar11 = DAT_10f8_4d88;
    GETCLIENTRECT(unaff_CS,&local_1c,unaff_SS);
    iVar7 = local_16 - local_1a;
    uVar10 = _DAT_10f8_4b60;
    GETWINDOWRECT(0x2cf0,local_24,unaff_SS);
    uVar8 = 0x2cf0;
    uVar9 = _DAT_10f8_4b60;
    GETCLIENTRECT(0x2cf0,local_2c,unaff_SS);
    local_12 = DAT_10f8_01ce * 5 + local_1c;
    local_14 = -(local_12 - local_18);
    local_10 = local_14 / 0x50;
    local_c = (undefined2 *)(((local_1e - local_22) - local_26) + local_2a);
    if (iVar7 < ((int)local_c + 0x50) * DAT_10f8_4cbc) {
      local_e = local_16 / DAT_10f8_4cbc;
      iVar7 = 0;
      if (0 < DAT_10f8_4cbc) {
        local_6 = (int *)0x0;
        local_c = (undefined2 *)&DAT_10f8_4b60;
        do {
          uVar2 = *local_c;
          iVar4 = ISICONIC(uVar8,uVar2,uVar9,uVar10,uVar11);
          if (iVar4 != 0) {
            SHOWWINDOW(0x2cf0,1);
          }
          MOVEWINDOW(0x2cf0,1,local_e,local_14,local_6,local_12);
          uVar8 = 0x1020;
          FUN_1020_0956(uVar2);
          local_6 = (int *)((int)local_6 + local_e);
          local_c = (undefined2 *)((int)local_c + 0x11);
          iVar7 = iVar7 + 1;
        } while (iVar7 < DAT_10f8_4cbc);
      }
    }
    else {
      local_e = iVar7;
      local_a = 0;
      piVar6 = local_5c;
      if (0 < DAT_10f8_4cbc) {
        local_8 = (int *)&DAT_10f8_4b6f;
        do {
          piVar3 = (int *)*local_8;
          if ((piVar3 == (int *)0x0) || (*(int *)(*piVar3 + 0x24) == 0)) {
            *piVar6 = (int)local_c + 0x50;
            piVar6[1] = (int)local_c;
            piVar6[2] = 0;
          }
          else {
            *piVar6 = (int)(((ulong)((*(int *)(*piVar3 + 0x24) + local_10) - 1) / (ulong)local_10) *
                           0x50) + (int)local_c;
            piVar6[1] = (int)local_c;
            piVar6[2] = (*(byte *)(*piVar3 + 9) & 0x40) >> 6;
          }
          local_8 = (int *)((int)local_8 + 0x11);
          piVar6 = piVar6 + 3;
          local_a = local_a + 1;
        } while (local_a < DAT_10f8_4cbc);
      }
      local_a = 0;
      local_6 = local_5c;
      iVar7 = local_e - DAT_10f8_4cbc * (int)local_c;
      uVar5 = local_10;
      if (iVar7 != 0) {
        iVar4 = 0;
        do {
          if (local_6[1] < *local_6) {
            if (iVar7 < 0x50) {
              local_6[1] = local_6[1] + iVar7;
              iVar7 = 0;
            }
            else {
              local_6[1] = local_6[1] + 0x50;
              iVar7 = iVar7 + -0x50;
            }
            uVar5 = 1;
          }
          iVar4 = iVar4 + 1;
          if (DAT_10f8_4cbc == iVar4) {
            if (uVar5 == 0) break;
            uVar5 = 0;
            iVar4 = 0;
          }
          local_6 = local_5c + iVar4 * 3;
        } while (iVar7 != 0);
      }
      iVar4 = 0;
      local_6 = local_5c;
      while (iVar7 != 0) {
        if (local_6[2] == 0) {
          if (iVar7 < 0x50) {
            local_6[1] = local_6[1] + iVar7;
            iVar7 = 0;
          }
          else {
            local_6[1] = local_6[1] + 0x50;
            iVar7 = iVar7 + -0x50;
          }
          uVar5 = 1;
        }
        iVar4 = iVar4 + 1;
        if (DAT_10f8_4cbc == iVar4) {
          if (uVar5 == 0) break;
          uVar5 = 0;
          iVar4 = 0;
        }
        local_6 = local_5c + iVar4 * 3;
      }
      local_a = 0;
      local_6 = (int *)0x0;
      if (0 < DAT_10f8_4cbc) {
        piVar6 = local_5c + 1;
        local_c = (undefined2 *)&DAT_10f8_4b60;
        do {
          uVar10 = *local_c;
          iVar7 = ISICONIC(uVar8,uVar10,uVar9);
          if (iVar7 != 0) {
            SHOWWINDOW(0x2cf0,1);
          }
          MOVEWINDOW(0x2cf0,1,*piVar6,local_14,local_6,local_12);
          uVar8 = 0x1020;
          FUN_1020_0956(uVar10);
          piVar1 = piVar6;
          piVar6 = piVar6 + 3;
          local_6 = (int *)((int)local_6 + *piVar1);
          local_c = (undefined2 *)((int)local_c + 0x11);
          local_a = local_a + 1;
        } while (local_a < DAT_10f8_4cbc);
      }
    }
  }
  return;
}


