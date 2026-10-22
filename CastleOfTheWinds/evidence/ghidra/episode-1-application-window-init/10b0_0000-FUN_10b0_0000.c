// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:0000; signature and types are provisional.
// Calls: [FUN_1058_1f58, COMMDLG::GETSAVEFILENAME, FUN_1058_1fac, KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK, FUN_1048_05f2, KERNEL::LSTRCPY, FUN_10b0_01fe]
// Callers: [TEXTFILEWNDPROC, FUN_1038_04a4, WNDPROC]

undefined2 __cdecl16far FUN_10b0_0000(void)

{
  char *pcVar1;
  undefined2 *puVar2;
  char *pcVar3;
  bool bVar4;
  undefined2 *puVar5;
  char *pcVar6;
  uint uVar7;
  uint uVar8;
  int iVar9;
  char *pcVar10;
  undefined2 *puVar11;
  undefined2 unaff_SS;
  char local_f4 [82];
  char local_a2 [80];
  undefined2 local_52;
  undefined2 local_50;
  undefined2 local_4e;
  undefined2 local_4a;
  undefined2 local_48;
  undefined2 local_3e;
  undefined2 local_3c;
  char *local_3a;
  undefined2 local_a;
  
                    /* Segment:    23
                       Offset:     0003add0
                       Length:     2efa
                       Min Alloc:  2efa
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  bVar4 = true;
  local_a = 0;
  while (puVar5 = (undefined2 *)FUN_1058_1f58(0x30,0x42), puVar5 == (undefined2 *)0x0) {
    if (!bVar4) {
      return 0;
    }
    FUN_1048_05f2();
    bVar4 = false;
  }
  pcVar6 = (char *)LOCALLOCK(0x1058,puVar5);
  LSTRCPY(0x2cf0,0x1e5,0x2cf0,pcVar6);
  uVar7 = 0xffff;
  pcVar10 = pcVar6;
  do {
    if (uVar7 == 0) break;
    uVar7 = uVar7 - 1;
    pcVar1 = pcVar10;
    pcVar10 = pcVar10 + 1;
  } while (*pcVar1 != '\0');
  pcVar6 = pcVar6 + ~uVar7;
  LSTRCPY(0x2cf0,0x1df,0x2cf0,pcVar6);
  uVar7 = 0xffff;
  pcVar10 = pcVar6;
  do {
    if (uVar7 == 0) break;
    uVar7 = uVar7 - 1;
    pcVar1 = pcVar10;
    pcVar10 = pcVar10 + 1;
  } while (*pcVar1 != '\0');
  pcVar6[~uVar7] = '\0';
  pcVar6 = (char *)&DAT_10f8_48c2;
  pcVar10 = local_a2;
  uVar7 = 0xffff;
  do {
    if (uVar7 == 0) break;
    uVar7 = uVar7 - 1;
    pcVar1 = pcVar6;
    pcVar6 = pcVar6 + 1;
  } while (*pcVar1 != '\0');
  uVar7 = ~uVar7;
  pcVar6 = pcVar6 + -uVar7;
  for (uVar8 = uVar7 >> 1; uVar8 != 0; uVar8 = uVar8 - 1) {
    pcVar3 = pcVar10;
    pcVar10 = pcVar10 + 2;
    pcVar1 = pcVar6;
    pcVar6 = pcVar6 + 2;
    *(undefined2 *)pcVar3 = *(undefined2 *)pcVar1;
  }
  for (uVar7 = (uint)((uVar7 & 1) != 0); uVar7 != 0; uVar7 = uVar7 - 1) {
    pcVar3 = pcVar10;
    pcVar10 = pcVar10 + 1;
    pcVar1 = pcVar6;
    pcVar6 = pcVar6 + 1;
    *pcVar3 = *pcVar1;
  }
  if (DAT_10f8_48c2 == '\0') {
    local_f4[2] = 0;
  }
  else {
    pcVar10 = (char *)&DAT_10f8_48c2;
    pcVar6 = local_f4;
    uVar7 = 0xffff;
    do {
      if (uVar7 == 0) break;
      uVar7 = uVar7 - 1;
      pcVar1 = pcVar10;
      pcVar10 = pcVar10 + 1;
    } while (*pcVar1 != '\0');
    uVar7 = ~uVar7;
    pcVar10 = pcVar10 + -uVar7;
    for (uVar8 = uVar7 >> 1; pcVar6 = pcVar6 + 2, uVar8 != 0; uVar8 = uVar8 - 1) {
      pcVar1 = pcVar10;
      pcVar10 = pcVar10 + 2;
      *(undefined2 *)pcVar6 = *(undefined2 *)pcVar1;
    }
    for (uVar7 = (uint)((uVar7 & 1) != 0); uVar7 != 0; uVar7 = uVar7 - 1) {
      pcVar3 = pcVar6;
      pcVar6 = pcVar6 + 1;
      pcVar1 = pcVar10;
      pcVar10 = pcVar10 + 1;
      *pcVar3 = *pcVar1;
    }
    pcVar10 = local_f4 + 2;
    uVar7 = 0xffff;
    do {
      if (uVar7 == 0) break;
      uVar7 = uVar7 - 1;
      pcVar1 = pcVar10;
      pcVar10 = pcVar10 + 1;
    } while (*pcVar1 != '\0');
    for (pcVar10 = local_f4 + ~uVar7; (local_f4 + 2 < pcVar10 && (*pcVar10 != '\\'));
        pcVar10 = pcVar10 + -1) {
    }
    *pcVar10 = '\0';
    if (local_f4 + 2 < pcVar10) {
      pcVar10 = pcVar10 + 1;
      pcVar6 = local_a2;
      uVar7 = 0xffff;
      do {
        if (uVar7 == 0) break;
        uVar7 = uVar7 - 1;
        pcVar1 = pcVar10;
        pcVar10 = pcVar10 + 1;
      } while (*pcVar1 != '\0');
      uVar7 = ~uVar7;
      pcVar10 = pcVar10 + -uVar7;
      for (uVar8 = uVar7 >> 1; uVar8 != 0; uVar8 = uVar8 - 1) {
        pcVar3 = pcVar6;
        pcVar6 = pcVar6 + 2;
        pcVar1 = pcVar10;
        pcVar10 = pcVar10 + 2;
        *(undefined2 *)pcVar3 = *(undefined2 *)pcVar1;
      }
      for (uVar7 = (uint)((uVar7 & 1) != 0); uVar7 != 0; uVar7 = uVar7 - 1) {
        pcVar3 = pcVar6;
        pcVar6 = pcVar6 + 1;
        pcVar1 = pcVar10;
        pcVar10 = pcVar10 + 1;
        *pcVar3 = *pcVar1;
      }
    }
  }
  puVar11 = &local_52;
  for (iVar9 = 0x48; iVar9 != 0; iVar9 = iVar9 + -1) {
    puVar2 = puVar11;
    puVar11 = (undefined2 *)((int)puVar11 + 1);
    *(undefined1 *)puVar2 = 0;
  }
  local_52 = 0x48;
  local_50 = 0;
  local_4e = DAT_10f8_4cc0;
  local_4a = *puVar5;
  local_48 = 0x10f8;
  local_3e = 1;
  local_3c = 0;
  local_3a = local_a2;
  iVar9 = GETSAVEFILENAME(0x2cf0,&local_52);
  if ((iVar9 != 0) && (iVar9 = FUN_10b0_01fe(local_a2), iVar9 != 0)) {
    local_a = 1;
  }
  LOCALUNLOCK(0x2cf0,puVar5);
  FUN_1058_1fac(puVar5);
  return local_a;
}


